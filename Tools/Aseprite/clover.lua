-- Draws a 16x16 four-leaf clover (bold outline + flat shading) and saves it as .aseprite (+ a PNG preview).
-- Usage: Aseprite.exe -b --script-param out=<file.aseprite> --script-param preview=<file.png> --script clover.lua

local W, H = 24, 24
local out = app.params["out"]
local preview = app.params["preview"]

local rgba = app.pixelColor.rgba
local OUTLINE = rgba(28, 64, 38, 255)
local DARK    = rgba(46, 125, 60, 255)
local MID     = rgba(76, 175, 80, 255)
local LIGHT   = rgba(129, 212, 110, 255)
local SHINE   = rgba(214, 248, 176, 255)
local STEM    = rgba(56, 142, 60, 255)

local cx, cy = 11.0, 10.0
local A, B, R = 5.3, 1.8, 2.4              -- lobe distance from centre, lobe spread, lobe radius
local dirs = { {0,-1}, {1,0}, {0,1}, {-1,0} } -- up, right, down, left (y grows downward)

-- Heart-shaped leaf pointing away from the centre along (dx, dy).
local function inLeaf(px, py, dx, dy)
  local x, y = px - cx, py - cy
  local u = x * dx + y * dy
  local v = -x * dy + y * dx
  local function circ(cu, cv) return (u - cu)^2 + (v - cv)^2 <= R * R end
  if circ(A, B) or circ(A, -B) then return true end
  -- Narrow wedge joining the lobes to the centre, so the leaves stay separated along the diagonals.
  return u >= 0 and u <= A and math.abs(v) <= (u / A) * (B + R * 0.5)
end

-- grid[y][x]: nil = empty, "leaf" or "stem"
local grid = {}
for y = 0, H - 1 do
  grid[y] = {}
  for x = 0, W - 1 do
    for _, d in ipairs(dirs) do
      if inLeaf(x + 0.5, y + 0.5, d[1], d[2]) then grid[y][x] = "leaf" end
    end
  end
end

-- Stem curving down-right between the bottom and right leaves.
local stem = { {13,12}, {14,13}, {15,14}, {16,15}, {16,16}, {17,17}, {17,18}, {18,19}, {18,20} }
for _, p in ipairs(stem) do
  if grid[p[2]][p[1]] == nil then grid[p[2]][p[1]] = "stem" end
end

local function filled(x, y)
  return x >= 0 and y >= 0 and x < W and y < H and grid[y][x] ~= nil
end

local img = Image(W, H, ColorMode.RGB)
for y = 0, H - 1 do
  for x = 0, W - 1 do
    local c = grid[y][x]
    if c == "stem" then
      img:drawPixel(x, y, STEM)
    elseif c == "leaf" then
      -- Light from the top-left: lit edges are lighter, shadowed edges darker.
      local litEdge = not filled(x - 1, y) or not filled(x, y - 1)
      local shadeEdge = not filled(x + 1, y) or not filled(x, y + 1)
      if shadeEdge then img:drawPixel(x, y, DARK)
      elseif litEdge then img:drawPixel(x, y, LIGHT)
      else img:drawPixel(x, y, MID) end
    elseif filled(x - 1, y) or filled(x + 1, y) or filled(x, y - 1) or filled(x, y + 1) then
      img:drawPixel(x, y, OUTLINE)
    end
  end
end

-- Leaf space (u outward, v sideways) back to pixel coordinates.
local function toPixel(u, v, d)
  return math.floor(cx + u * d[1] - v * d[2]), math.floor(cy + u * d[2] + v * d[1])
end

local function isInterior(x, y)
  return grid[y] and grid[y][x] == "leaf"
    and filled(x - 1, y) and filled(x + 1, y) and filled(x, y - 1) and filled(x, y + 1)
end

for _, d in ipairs(dirs) do
  -- Midrib: a darker crease from the centre toward the heart's notch.
  for u = 1.0, A - 0.2, 0.5 do
    local x, y = toPixel(u, 0, d)
    if isInterior(x, y) then img:drawPixel(x, y, DARK) end
  end
  -- Shine on the lobe that faces the top-left light.
  for _, side in ipairs({ -1, 1 }) do
    local x, y = toPixel(A + 0.5, side * B, d)
    local lx, ly = x - 1, y - 1
    if isInterior(lx, ly) and (lx + ly) < (cx + cy) + 2 then img:drawPixel(lx, ly, SHINE) end
  end
end

-- Darker heart where the four leaves meet.
for _, p in ipairs({ {10,9}, {11,9}, {10,10}, {11,10} }) do img:drawPixel(p[1], p[2], DARK) end

local spr = Sprite(W, H, ColorMode.RGB)
spr.layers[1].name = "Clover"
local cel = spr.layers[1]:cel(1)
if cel then cel.image = img else spr:newCel(spr.layers[1], 1, img, Point(0, 0)) end

spr:saveAs(out)
if preview then
  local big = Image(img)
  big:resize(W * 16, H * 16)
  big:saveAs(preview)
end
spr:close()
print("saved " .. out)
