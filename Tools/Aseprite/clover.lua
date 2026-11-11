-- The four-leaf clover (currency icon, flying clovers and the office-entrance lucky jinx), in the house
-- pixel style: 16 px per unit, four heart-shaped leaves lit from the top-left, selective outline.
-- Usage: Aseprite.exe -b --script-param out=<file.aseprite> [--script-param preview=<file.png>] --script clover.lua

local out = app.params["out"]
local preview = app.params["preview"]
assert(out, "missing --script-param out=<file.aseprite>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local C, canvas = lib.C, lib.canvas

local LEAF, LEAF_D, LEAF_L, SHINE = C"5cc46a", C"3e9a50", C"8ee08c", C"d6f8b0"

local c = canvas(20, 20)
local cx, cy = 9.5, 8.5
local A, B, R = 4.6, 1.7, 2.0                  -- lobe distance from the centre, lobe spread, lobe radius
local dirs = { { 0, -1 }, { 1, 0 }, { 0, 1 }, { -1, 0 } }

-- Heart-shaped leaf pointing away from the centre along (dx, dy).
local function inLeaf(px, py, d)
  local x, y = px - cx, py - cy
  local u = x * d[1] + y * d[2]
  local v = -x * d[2] + y * d[1]
  if (u - A) ^ 2 + (v - B) ^ 2 <= R * R or (u - A) ^ 2 + (v + B) ^ 2 <= R * R then return true end
  return u >= 0 and u <= A and math.abs(v) <= (u / A) * (B + R * 0.3)
end
local function inAny(px, py) for _, d in ipairs(dirs) do if inLeaf(px, py, d) then return true end end return false end

-- stem curving down to the right, under the leaves
c:line(11, 12, 13, 15, LEAF_D); c:line(13, 15, 14, 18, LEAF_D)
c:shape(inAny, LEAF)
c:shape(function(x, y) return inAny(x, y) and (not inAny(x + 1, y) or not inAny(x, y + 1)) end, LEAF_D)
c:shape(function(x, y) return inAny(x, y) and (not inAny(x - 1, y) or not inAny(x, y - 1)) and inAny(x + 1, y) and inAny(x, y + 1) end, LEAF_L)
-- creases along the diagonals separate the four leaves; a notch at each leaf tip makes it a heart
for t = 1, 7 do
  for _, s in ipairs({ { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } }) do
    local x, y = math.floor(cx + s[1] * (t - 0.5)), math.floor(cy + s[2] * (t - 0.5))
    if c:opaque(x, y) then c:px(x, y, t >= 4 and lib.CLEAR or LEAF_D) end
  end
end
for _, d in ipairs(dirs) do
  local tipU = A + R - 0.4
  local x, y = math.floor(cx + d[1] * tipU), math.floor(cy + d[2] * tipU)
  c:px(x, y, lib.CLEAR)
end
-- the creases meet in a darker heart, a shine on the top-left leaf
c:rect(9, 8, 2, 2, LEAF_D)
c:px(7, 4, SHINE); c:px(8, 3, SHINE); c:px(4, 7, SHINE)
c:selout(C"1f4a2a")

lib.save(c, app.fs.filePath(out), app.fs.fileTitle(out))
if preview then lib.scaled(c.img, 16):saveAs(preview) end
print("saved " .. out)
