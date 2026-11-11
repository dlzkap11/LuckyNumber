-- Protagonist design candidates, drawn on the same 48 x 72 rig canvas as protagonist.lua (16 px per unit,
-- body bottom at row 69) so the chosen one can replace Hero_Base / faces without touching the game code.
-- Writes one comparison sheet: each row is a candidate, shown in the bedroom and with three expressions.
--
-- Pixel polish used here (to be carried over to protagonist.lua for the chosen design):
--   * selective outline ("selout"): the outline takes a dark tone of the colour it borders, not flat black
--   * shading as clean crescents (shape minus the shape shifted toward the light), stray pixels removed
--   * hair edges built from ellipses, so curves step evenly instead of diagonal jaggies
--   * highlights as small clusters, never lone pixels
--
-- Usage:
--   Aseprite.exe -b --script-param out=<png path> --script-param room=<Room_Bedroom.aseprite> --script-param stand=<Prop_Nightstand.aseprite> --script hero_candidates.lua

local outPath = app.params["out"]
assert(outPath, "missing --script-param out=<png>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas

local INK_OUT = C"241826"
local H = {
  skin = C"ffdcc4", skin_d = C"f2b293", skin_l = C"fff1e6",
  ink = C"3b2433", mouth = C"c0505f", mouth_in = C"7a2a3e", tongue = C"ff8fa0",
  blush = C"ffa9a5", white = C"ffffff", sweat = C"8fd8ff",
  shirt = C"f6f7fb", shirt_d = C"c8cde0",
  tie = C"e5485c", tie_d = C"a72c42",
  navy = C"3f5291", navy_d = C"2c3a6c", navy_l = C"5a70b4",
  grey = C"8d95ac", grey_d = C"687089", grey_l = C"aeb5c8",
  belt = C"4a3020", gold = C"f0c24a",
}

local HAIR = {
  brown = { C"5c3b2e", C"3c2520", C"8c5c45" },
  black = { C"34303f", C"201c29", C"57526a" },
  ginger = { C"c4683a", C"8f4527", C"e8945e" },
  choco = { C"6b4636", C"482c22", C"9a6a50" },
}

local function inEll(x, y, cx, cy, rx, ry)
  local dx, dy = (x - cx) / rx, (y - cy) / ry
  return dx * dx + dy * dy <= 1
end
local function superEll(x, y, cx, cy, rx, ry, e)
  return (math.abs(x - cx) / rx) ^ e + (math.abs(y - cy) / ry) ^ e <= 1
end

-- ---------------------------------------------------------------- polish helpers

-- Fill a shape, then shade the part that is not covered by the shape shifted toward the top-left light.
local function shaded(c, test, base, dark, dx, dy)
  dx, dy = dx or 2, dy or 2
  c:shape(test, base)
  c:shape(function(x, y) return test(x, y) and not test(x + dx, y + dy) end, dark)
end

-- Remove lone pixels of `col` (fewer than two same-coloured 4-neighbours) by giving them `into`.
local function despeckle(c, col, into)
  local snap = Image(c.img)
  local function at(x, y)
    if x < 0 or y < 0 or x >= c.iw or y >= c.ih then return CLEAR end
    return snap:getPixel(x, y)
  end
  for y = 0, c.ih - 1 do
    for x = 0, c.iw - 1 do
      if snap:getPixel(x, y) == col then
        local n = 0
        for _, d in ipairs({ { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } }) do if at(x + d[1], y + d[2]) == col then n = n + 1 end end
        if n < 1 then c.img:drawPixel(x, y, into) end
      end
    end
  end
end

-- Selective outline: each outline pixel is a dark tone of the colour it touches (prefers the pixel above,
-- so tops read lighter than the shadowed bottoms).
local function selout(c)
  local snap = Image(c.img)
  local function at(x, y)
    if x < 0 or y < 0 or x >= c.iw or y >= c.ih then return CLEAR end
    return snap:getPixel(x, y)
  end
  for y = 0, c.ih - 1 do
    for x = 0, c.iw - 1 do
      if pc.rgbaA(at(x, y)) == 0 then
        local up, down, left, right = at(x, y + 1), at(x, y - 1), at(x + 1, y), at(x - 1, y)
        local src, t = nil, 0.72
        if pc.rgbaA(up) > 0 then src, t = up, 0.62          -- pixel below me: I'm above the shape (lit top)
        elseif pc.rgbaA(left) > 0 then src = left
        elseif pc.rgbaA(right) > 0 then src = right
        elseif pc.rgbaA(down) > 0 then src, t = down, 0.8 end -- under the shape: darkest
        if src then c.img:drawPixel(x, y, mix(src, INK_OUT, t)) end
      end
    end
  end
end

-- ---------------------------------------------------------------- shared parts

local function bean(x, y) return y <= 69 and superEll(x, y, 23.5, 55, 13.5, 14.5, 2.6) end
local function roundHead(x, y) return inEll(x, y, 23.5, 24, 16.5, 15.5) end

local function hands(c, lx, rx, y)
  for _, hx in ipairs({ lx, rx }) do
    shaded(c, function(x, yy) return inEll(x, yy, hx, y, 3.3, 3.3) end, H.skin, H.skin_d, 1, 1)
  end
end

local function shirtAndTie(c, body, topRow, splitRow)
  shaded(c, function(x, y) return body(x, y) and y < splitRow end, H.shirt, H.shirt_d, 3, 0)
  shaded(c, function(x, y) return body(x, y) and y >= splitRow end, H.navy, H.navy_d, 3, 1)
  c:shape(function(x, y) return body(x, y) and (y == splitRow - 1) end, H.belt)
  c:rect(22, splitRow - 1, 4, 1, H.gold)
  -- collar points + tie
  c:hl(19, 22, topRow, H.white); c:hl(20, 22, topRow + 1, H.white)
  c:hl(25, 28, topRow, H.white); c:hl(25, 27, topRow + 1, H.white)
  c:rect(22, topRow, 4, 2, H.tie)
  for y = topRow + 2, splitRow - 4 do
    local len = splitRow - 4 - (topRow + 2)
    local t = y - (topRow + 2)
    local half = t < len - 1 and (t < 2 and 1 or 2) or 1
    c:hl(24 - half, 23 + half, y, H.tie); c:px(23 + half, y, H.tie_d)
  end
  c:rect(23, splitRow - 3, 2, 1, H.tie_d)
end

-- Jacket version: V-neck shirt + tie inside a coloured jacket.
local function suit(c, body, topRow, col, dark, light)
  shaded(c, function(x, y) return body(x, y) end, col, dark, 3, 1)
  local function inV(x, y) return y >= topRow and y <= topRow + 11 and math.abs(x - 23.5) <= 5 - (y - topRow) * 0.42 end
  c:shape(inV, H.shirt)
  c:rect(22, topRow, 4, 2, H.tie)
  for y = topRow + 2, topRow + 10 do c:hl(23, 24, y, H.tie) end
  c:px(24, topRow + 4, H.tie_d); c:px(24, topRow + 7, H.tie_d)
  -- lapel edges
  c:shape(function(x, y) return not inV(x, y) and y >= topRow and y <= topRow + 12 and body(x, y)
    and (inV(x - 1, y) or inV(x + 1, y)) end, light)
  c:rect(23, topRow + 14, 2, 2, dark)                         -- button
end

-- ---------------------------------------------------------------- faces
-- eyes: two x positions (left col of each 2-px eye), eye top row; mouth centre col (between two px), row.
local function drawFace(c, f, expr)
  local ey, mx, my = f.ey, f.mx, f.my
  c:rect(f.eyes[1] - 5, ey + 3, 3, 1, H.blush); c:rect(f.eyes[2] + 4, ey + 3, 3, 1, H.blush)
  if expr == "calm" then
    for _, x in ipairs(f.eyes) do c:rect(x, ey, 2, 3, H.ink); c:px(x, ey, H.white) end
    c:px(mx - 2, my, H.mouth); c:hl(mx - 1, mx, my + 1, H.mouth); c:px(mx + 1, my, H.mouth)
  elseif expr == "shocked" then
    for _, x in ipairs(f.eyes) do
      c:rect(x - 1, ey - 1, 4, 4, H.ink); c:rect(x, ey, 2, 2, H.white)
      c:px(x - 1, ey - 1, f.skinUnder); c:px(x + 2, ey - 1, f.skinUnder); c:px(x - 1, ey + 2, f.skinUnder); c:px(x + 2, ey + 2, f.skinUnder)
    end
    c:rect(mx - 1, my, 2, 2, H.mouth_in)
    c:rect(f.eyes[2] + 7, ey - 9, 1, 2, H.sweat); c:rect(f.eyes[2] + 6, ey - 7, 3, 2, H.sweat)
  elseif expr == "happy" then
    for _, x in ipairs(f.eyes) do c:px(x - 1, ey + 2, H.ink); c:hl(x, x + 1, ey + 1, H.ink); c:px(x + 2, ey + 2, H.ink) end
    c:hl(mx - 2, mx + 1, my, H.mouth_in); c:hl(mx - 1, mx, my + 1, H.tongue)
  end
  if f.glasses then
    for _, x in ipairs(f.eyes) do
      local cx, cy = x + 1, ey + 1.5
      c:shape(function(px, py) local d = math.sqrt((px - cx) ^ 2 + (py - cy) ^ 2); return d >= 3.3 and d <= 4.4 end, f.glasses)
    end
    c:hl(f.eyes[1] + 5, f.eyes[2] - 3, ey, f.glasses)
  end
end

-- ---------------------------------------------------------------- candidates

local candidates = {}

-- 1. The current design, cleaned up: round head, side-swept fringe, bean body with shirt + tie.
candidates[1] = function(expr)
  local c = canvas(48, 72)
  local hair = HAIR.brown
  shirtAndTie(c, bean, 41, 60)
  hands(c, 8.5, 38.5, 53)
  shaded(c, roundHead, H.skin, H.skin_d, 2, 2)
  local function inHair(x, y)
    if not inEll(x, y, 23.5, 21.5, 17.5, 14.5) then return false end
    if inEll(x, y, 27, 31.5, 15, 13.5) and y > 12 then return false end
    return y <= 31
  end
  shaded(c, inHair, hair[1], hair[2], 1, 1)
  c:hl(13, 17, 10, hair[3]); c:hl(11, 13, 11, hair[3])
  for _, p in ipairs({ { 25, 6 }, { 26, 5 }, { 27, 4 }, { 28, 4 }, { 29, 5 }, { 26, 6 } }) do c:px(p[1], p[2], hair[1]) end
  drawFace(c, { eyes = { 21, 30 }, ey = 23, mx = 26, my = 26, skinUnder = H.skin }, expr)
  despeckle(c, H.skin_d, H.skin)
  selout(c)
  return c
end

-- 2. Mochi: head and body are one soft egg; a little hair cap and a sprout, collar + tie on the belly.
candidates[2] = function(expr)
  local c = canvas(48, 72)
  local function blob(x, y) return y <= 69 and superEll(x, y, 23.5, 46.5, 18, 23, 2.3) end
  shaded(c, function(x, y) return blob(x, y) and y < 50 end, H.skin, H.skin_d, 3, 2)
  shaded(c, function(x, y) return blob(x, y) and y >= 50 and y < 63 end, H.shirt, H.shirt_d, 3, 0)
  shaded(c, function(x, y) return blob(x, y) and y >= 63 end, H.navy, H.navy_d, 3, 1)
  c:hl(18, 22, 50, H.white); c:hl(25, 29, 50, H.white); c:rect(22, 50, 4, 2, H.tie)
  for y = 52, 59 do c:hl(23, 24, y, H.tie) end
  c:hl(22, 25, 58, H.tie); c:hl(23, 24, 60, H.tie_d)
  local hair = HAIR.choco
  local function cap(x, y) return blob(x, y) and y <= 30 and not inEll(x, y, 25, 34, 15, 8) end
  shaded(c, cap, hair[1], hair[2], 1, 1)
  c:hl(16, 20, 27, hair[3])
  -- sprout on top
  c:vl(24, 19, 23, C"5aa04a")
  c:ell(21.5, 18.5, 2.5, 1.5, C"7cc45e"); c:ell(27, 17.5, 3, 1.8, C"7cc45e")
  hands(c, 5.5, 41.5, 56)
  drawFace(c, { eyes = { 19, 28 }, ey = 37, mx = 24, my = 40, skinUnder = H.skin }, expr)
  despeckle(c, H.skin_d, H.skin)
  selout(c)
  return c
end

-- 3. Bowl cut + round glasses, grey suit: the nervous intern.
candidates[3] = function(expr)
  local c = canvas(48, 72)
  suit(c, bean, 41, H.grey, H.grey_d, H.grey_l)
  hands(c, 8.5, 38.5, 53)
  shaded(c, roundHead, H.skin, H.skin_d, 2, 2)
  local hair = HAIR.black
  local function inHair(x, y)
    if not inEll(x, y, 23.5, 22, 18, 15.5) then return false end
    if x < 9 or x > 38 then return y <= 29 end
    return y <= 18
  end
  shaded(c, inHair, hair[1], hair[2], 1, 1)
  c:hl(14, 19, 10, hair[3]); c:hl(26, 29, 9, hair[3])
  for x = 12, 36, 6 do c:px(x, 18, hair[2]) end               -- bowl-cut fringe notches
  drawFace(c, { eyes = { 20, 29 }, ey = 23, mx = 25, my = 27, skinUnder = H.skin, glasses = C"3b3550" }, expr)
  despeckle(c, H.skin_d, H.skin)
  selout(c)
  return c
end

-- 4. Navy suit, 2:8 parted hair with a springy cowlick, pocket square: the earnest salaryman.
candidates[4] = function(expr)
  local c = canvas(48, 72)
  suit(c, bean, 41, H.navy, H.navy_d, H.navy_l)
  c:rect(15, 46, 3, 1, H.white); c:px(16, 45, H.white)        -- pocket square
  hands(c, 8.5, 38.5, 53)
  shaded(c, roundHead, H.skin, H.skin_d, 2, 2)
  local hair = HAIR.ginger
  local function inHair(x, y)
    local top = inEll(x, y, 23.5, 21, 17.5, 14.5) or inEll(x, y, 28, 10, 10, 6)
    if not top then return false end
    if inEll(x, y, 23.5, 30.5, 15.5, 13) and y > 13 then return false end
    return y <= 29
  end
  shaded(c, inHair, hair[1], hair[2], 1, 1)
  c:line(17, 7, 15, 14, hair[2])                              -- the parting
  c:hl(20, 25, 7, hair[3]); c:hl(19, 21, 8, hair[3])
  for _, p in ipairs({ { 32, 3 }, { 33, 2 }, { 34, 1 }, { 35, 1 }, { 36, 2 }, { 36, 3 }, { 35, 4 } }) do c:px(p[1], p[2], hair[1]) end
  drawFace(c, { eyes = { 21, 30 }, ey = 23, mx = 26, my = 26, skinUnder = H.skin }, expr)
  despeckle(c, H.skin_d, H.skin)
  selout(c)
  return c
end

-- ---------------------------------------------------------------- sheet

local function loadImage(path)
  if not path then return nil end
  local spr = app.open(path)
  if not spr then return nil end
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  img:drawSprite(spr, 1)
  spr:close()
  return img
end

local room = loadImage(app.params["room"])
local stand = loadImage(app.params["stand"])

local CROP = { x = 104, y = 80, w = 104, h = 94 }        -- around the bedroom hero spot and nightstand
local CELL = 56
local names = { "calm", "shocked", "happy" }
local rows = #candidates
local SW = 10 + CROP.w + 6 + CELL * #names + 4
local SH = rows * (CROP.h + 6) + 6
local sheet = Image(SW, SH, ColorMode.RGB)
sheet:clear(C"d9d3e6")

local digit = canvas(3, 5, 0)
for i = 1, rows do
  local y0 = 6 + (i - 1) * (CROP.h + 6)
  -- candidate number
  local d = canvas(3, 5, 0); d:text(0, 0, tostring(i), INK_OUT)
  sheet:drawImage(lib.scaled(d.img, 2), Point(1, y0 + 4))
  -- in the bedroom
  local scene = Image(CROP.w, CROP.h, ColorMode.RGB)
  if room then scene:drawImage(room, Point(-CROP.x, -CROP.y)) else scene:clear(C"dcd4f2") end
  if stand then scene:drawImage(stand, Point(math.floor(160 + 1.6 * 16 - stand.width / 2 + 0.5) - CROP.x, math.floor(87 + 3.4 * 16 - stand.height / 2 + 0.5) - CROP.y)) end
  local hero = candidates[i]("calm").img
  -- hero spot (-1.3, -2.3); rig canvas centre at local (0, 0.25)
  scene:drawImage(hero, Point(math.floor(160 - 1.3 * 16 - hero.width / 2 + 0.5) - CROP.x, math.floor(87 + (2.3 - 0.25) * 16 - hero.height / 2 + 0.5) - CROP.y))
  sheet:drawImage(scene, Point(10, y0))
  -- expressions
  for j, e in ipairs(names) do
    local img = candidates[i](e).img
    sheet:drawImage(img, Point(10 + CROP.w + 6 + (j - 1) * CELL + (CELL - img.width) // 2, y0 + CROP.h - img.height - 4))
  end
end
lib.scaled(sheet, 4):saveAs(outPath)
print("saved " .. outPath)
