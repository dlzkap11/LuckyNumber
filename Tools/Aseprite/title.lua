-- Title logo: "JINX" over "FAIRY" in chunky rounded pixel letters (PNG, imported at 16 PPU by
-- Assets/Editor/UiArtImporter.cs, shown by GameUI.ShowTitle at a whole number of canvas units per pixel).
--
-- Letters are a 5 x 7 grid blown up 3x (3 px strokes) with their outer corners rounded off, filled
-- with a three-band gradient (JINX gold, FAIRY mint), outlined in the house dark and extruded 2 px
-- downward for depth. A few gold sparkles finish it.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<Assets/Art/UI> [--script-param preview=<dir>] --script title.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local C, P, CLEAR, pc = lib.C, lib.P, lib.CLEAR, lib.pc

local OUT = P.out
local SHADOW = C"1d1726"

local GLYPHS = {
  J = { "..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.." },
  I = { "###", ".#.", ".#.", ".#.", ".#.", ".#.", "###" },
  N = { "#...#", "##..#", "#.#.#", "#.#.#", "#..##", "#...#", "#...#" },
  X = { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
  F = { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
  A = { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
  R = { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
  Y = { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
}

local S = 3          -- px per glyph cell
local GAP = 3        -- px between letters
local LINE_GAP = 4   -- px between the two words
local PAD = 4        -- room for outline, extrusion and sparkles

local function wordWidth(word)
  local w = 0
  for i = 1, #word do w = w + #GLYPHS[word:sub(i, i)][1] * S + (i < #word and GAP or 0) end
  return w
end

local LINE_H = 7 * S
local W = math.max(wordWidth("JINX"), wordWidth("FAIRY")) + PAD * 2
local H = LINE_H * 2 + LINE_GAP + PAD * 2 + 2

-- mask[y][x] = band colour set for the letter pixel at (x, y)
local mask = {}
local function set(x, y, v) mask[y] = mask[y] or {}; mask[y][x] = v end
local function get(x, y) return mask[y] and mask[y][x] end

local function cell(g, cx, cy)
  local row = g[cy + 1]
  return row ~= nil and cx >= 0 and cx < #row and row:sub(cx + 1, cx + 1) == "#"
end

local function drawWord(word, top, colours)
  local x = math.floor((W - wordWidth(word)) / 2)
  -- Letter pixel at glyph cell (cx, cy), sub-pixel (px, py), coloured by its height in the line.
  local function plot(x0, cx, cy, px, py)
    local ly = cy * S + py
    local band = ly < 5 and colours[1] or (ly >= LINE_H - 5 and colours[3] or colours[2])
    set(x0 + cx * S + px, top + ly, band)
  end
  for i = 1, #word do
    local g = GLYPHS[word:sub(i, i)]
    -- Diagonal strokes (N, X, R, Y) only touch at cell corners; fill half of each of the two empty cells
    -- beside the join so the stroke runs as one smooth 45-degree band instead of a checkerboard.
    for cy = 0, 5 do
      for cx = 0, #g[1] - 1 do
        if cell(g, cx, cy) and cell(g, cx + 1, cy + 1) and not cell(g, cx + 1, cy) and not cell(g, cx, cy + 1) then
          for py = 0, S - 1 do
            for px = 0, S - 1 do
              if px < py then plot(x, cx + 1, cy, px, py) end
              if px > py then plot(x, cx, cy + 1, px, py) end
            end
          end
        end
        if cell(g, cx, cy) and cell(g, cx - 1, cy + 1) and not cell(g, cx - 1, cy) and not cell(g, cx, cy + 1) then
          for py = 0, S - 1 do
            for px = 0, S - 1 do
              if px + py > S - 1 then plot(x, cx - 1, cy, px, py) end
              if px + py < S - 1 then plot(x, cx, cy + 1, px, py) end
            end
          end
        end
      end
    end
    for cy = 0, 6 do
      for cx = 0, #g[1] - 1 do
        if cell(g, cx, cy) then
          for py = 0, S - 1 do
            for px = 0, S - 1 do
              -- Round the outer corner pixel of a cell that is a real bend (the stroke carries on in both
              -- directions away from the corner); plain stroke ends stay square instead of going pointy.
              local dx = px == 0 and -1 or (px == S - 1 and 1 or 0)
              local dy = py == 0 and -1 or (py == S - 1 and 1 or 0)
              local cut = dx ~= 0 and dy ~= 0
                and not cell(g, cx + dx, cy) and not cell(g, cx, cy + dy) and not cell(g, cx + dx, cy + dy)
                and cell(g, cx - dx, cy) and cell(g, cx, cy - dy)
              if not cut then
                local y = top + cy * S + py
                -- Three bands: light cap, base body, dark foot.
                local band = (cy * S + py) < 5 and colours[1] or ((cy * S + py) >= LINE_H - 5 and colours[3] or colours[2])
                set(x + cx * S + px, y, band)
              end
            end
          end
        end
      end
    end
    x = x + #g[1] * S + GAP
  end
end

drawWord("JINX", PAD, { C"fff2a6", C"ffd84a", C"e0a630" })
drawWord("FAIRY", PAD + LINE_H + LINE_GAP, { C"e6ffc8", C"a8e070", C"6cbf55" })

local img = Image(W, H, ColorMode.RGB)
img:clear(CLEAR)

-- Extrusion: the letter shape repeated 1 and 2 px lower in the shadow colour, under everything.
for y, row in pairs(mask) do
  for x in pairs(row) do
    for d = 1, 2 do
      if not get(x, y + d) then img:drawPixel(x, y + d, SHADOW) end
    end
  end
end

-- Outline ring around letters (and their extrusion).
local snap = Image(img)
local function filled(x, y)
  if get(x, y) then return true end
  if x < 0 or y < 0 or x >= W or y >= H then return false end
  return pc.rgbaA(snap:getPixel(x, y)) > 0
end
for y = 0, H - 1 do
  for x = 0, W - 1 do
    if not filled(x, y) and (filled(x - 1, y) or filled(x + 1, y) or filled(x, y - 1) or filled(x, y + 1)) then
      img:drawPixel(x, y, OUT)
    end
  end
end

-- Letters on top, with a 1 px white glint on the top-left pixel of each stroke run.
for y, row in pairs(mask) do
  for x, col in pairs(row) do
    local glint = not get(x, y - 1) and not get(x - 1, y)
    img:drawPixel(x, y, glint and C"ffffff" or col)
  end
end

-- Sparkles: small four-point stars in the corners around the words.
local function star(cx, cy, big)
  local L, M = C"fff8d0", C"ffd84a"
  img:drawPixel(cx, cy, L)
  for _, d in ipairs({ { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } }) do img:drawPixel(cx + d[1], cy + d[2], M) end
  if big then
    for _, d in ipairs({ { 2, 0 }, { -2, 0 }, { 0, 2 }, { 0, -2 } }) do img:drawPixel(cx + d[1], cy + d[2], M) end
  end
end
-- JINX is narrower than FAIRY, so the corners beside it are free.
local jinxLeft = math.floor((W - wordWidth("JINX")) / 2)
local jinxRight = jinxLeft + wordWidth("JINX")
star(jinxRight + 6, PAD + 4, true)
star(jinxLeft - 6, PAD + 13, false)

img:saveAs(outDir .. "/UI_Logo.png")
if previewDir then lib.scaled(img, 8):saveAs(previewDir .. "/UI_Logo.png") end
print("saved UI_Logo " .. W .. "x" .. H)
