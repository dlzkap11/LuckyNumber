-- Simplified variants of the current protagonist (protagonist.lua), for comparison only: nothing in the
-- game changes. Same 40 x 46 rig canvas and face placement, so a chosen variant can replace the original.
--
-- Rows of the sheet: 0 = the current design, 1..4 = progressively simpler candidates.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<png> --script-param room=<Room_Bedroom.aseprite> --script-param bed=<Prop_Bed.aseprite> --script-param stand=<Prop_Nightstand.aseprite> --script hero_simple.lua

local outPath = app.params["out"]
assert(outPath, "missing --script-param out=<png>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.canvas

local INK_OUT = C"2a1a28"
local H = {
  skin = C"ffe2cc", skin_d = C"f6b99c",
  hair = C"6b4434", hair_d = C"4a2c24", hair_l = C"a06a4c",
  ink = C"2e1d2b", ink_l = C"6a4a7a", white = C"ffffff",
  blush = C"ff9fa0", mouth = C"c2475c", mouth_in = C"8a2c44", tongue = C"ff8fa3", sweat = C"8fd8ff",
  shirt = C"ffffff", shirt_d = C"d3d8ea",
  tie = C"ec4a5f", tie_d = C"ae2f4b",
  pants = C"3f5291", pants_d = C"2c3a6c",
  belt = C"5a3a2a", gold = C"f4c64e",
}

-- The candidates. Each flag removes one kind of detail.
local VARIANTS = {
  { label = "0", fringe = 4, strands = true, shine = "full", foreheadShadow = true, belt = true, collar = true, shade = true, eyes = "big" },
  { label = "1", fringe = 4, strands = false, shine = "one", foreheadShadow = false, belt = false, collar = true, shade = true, eyes = "big" },
  { label = "2", fringe = 4, strands = false, shine = "one", foreheadShadow = false, belt = false, collar = false, shade = false, eyes = "big" },
  { label = "3", fringe = 3, strands = false, shine = "one", foreheadShadow = false, belt = false, collar = false, shade = true, eyes = "dot" },
  { label = "4", fringe = 2, strands = false, shine = "none", foreheadShadow = false, belt = false, collar = false, shade = false, eyes = "pill" },
}

-- --script-param set=eyes: the original look with only the eyes swapped (labels match the eye style above).
if app.params["set"] == "eyes" then
  local original = VARIANTS[1]
  local function with(label, eyes)
    local v = {}
    for k, val in pairs(original) do v[k] = val end
    v.label, v.eyes, v.keepMouth = label, eyes, true
    return v
  end
  VARIANTS = { with("0", "big"), with("3", "dot"), with("4", "pill") }
end

local function inEll(x, y, cx, cy, rx, ry)
  local dx, dy = (x - cx) / rx, (y - cy) / ry
  return dx * dx + dy * dy <= 1
end

local function selout(c)
  local snap = Image(c.img)
  local function at(x, y)
    if x < 0 or y < 0 or x >= c.iw or y >= c.ih then return CLEAR end
    return snap:getPixel(x, y)
  end
  for y = 0, c.ih - 1 do
    for x = 0, c.iw - 1 do
      if pc.rgbaA(at(x, y)) == 0 then
        local below, above, right, left = at(x, y + 1), at(x, y - 1), at(x + 1, y), at(x - 1, y)
        local src, t
        if pc.rgbaA(below) > 0 then src, t = below, 0.6
        elseif pc.rgbaA(right) > 0 then src, t = right, 0.7
        elseif pc.rgbaA(left) > 0 then src, t = left, 0.72
        elseif pc.rgbaA(above) > 0 then src, t = above, 0.8 end
        if src then c.img:drawPixel(x, y, mix(src, INK_OUT, t)) end
      end
    end
  end
end

-- ---------------------------------------------------------------- shapes (identical to protagonist.lua)
local function inHead(x, y) return inEll(x, y, 20, 18.5, 15, 12) end
local function inCap(x, y) return inEll(x, y, 20, 14.5, 16.5, 12) end
local FRINGE4 = {
  [7] = 14, [8] = 15, [9] = 16, [10] = 16, [11] = 15, [12] = 13,
  [13] = 13, [14] = 15, [15] = 16, [16] = 17, [17] = 17, [18] = 16, [19] = 14,
  [20] = 13, [21] = 14, [22] = 16, [23] = 16, [24] = 16, [25] = 15, [26] = 13,
  [27] = 12, [28] = 13, [29] = 14, [30] = 15, [31] = 16, [32] = 17,
}
-- Fewer, bigger locks: { centre col, tip row, half width }
local LOCKS = {
  [3] = { { 11, 16.5, 4.4 }, { 19.5, 17.5, 4.4 }, { 28, 16.5, 4.4 } },
  [2] = { { 13.5, 15.5, 6.8 }, { 26.5, 14.5, 6.8 } },
}
local SIDES = { [4] = 22, [5] = 25, [6] = 26, [33] = 25, [34] = 23, [35] = 20 }

local function makeHairBottom(v)
  return function(x)
    if SIDES[x] then return SIDES[x] end
    if x < 4 or x > 35 then return 18 end
    if x < 7 or x > 32 then return 30 end
    if v.fringe == 4 then return FRINGE4[x] end
    local best = -math.huge
    for _, l in ipairs(LOCKS[v.fringe]) do
      local d = (x + 0.5 - l[1]) / l[3]
      best = math.max(best, l[2] - d * d * 4)
    end
    return math.floor(best)
  end
end

local BODY = {
  [29] = { 13, 26 }, [30] = { 12, 27 },
  [31] = { 11, 28 }, [32] = { 11, 28 }, [33] = { 11, 28 }, [34] = { 11, 28 }, [35] = { 11, 28 }, [36] = { 11, 28 },
  [37] = { 11, 28 }, [38] = { 11, 28 }, [39] = { 11, 28 }, [40] = { 11, 28 }, [41] = { 11, 28 }, [42] = { 11, 28 },
  [43] = { 12, 27 }, [44] = { 13, 26 }, [45] = { 15, 24 },
}
local function inBody(x, y) local r = BODY[y]; return r ~= nil and x >= r[1] and x <= r[2] end

-- ---------------------------------------------------------------- parts

local function base(v)
  local c = canvas(40, 46)
  local hairBottom = makeHairBottom(v)
  local function inHair(x, y) return inCap(x + 0.5, y + 0.5) and y <= hairBottom(x) end

  for y = 29, 45 do
    for x = 11, 28 do
      if inBody(x, y) then
        local r = BODY[y]
        local shadeCol = v.shade and (x >= r[2] - 1)
        local col
        if y >= 40 or (not v.belt and y == 39) then col = (shadeCol or (v.shade and y == 45)) and H.pants_d or H.pants
        elseif y == 39 then col = H.belt
        else col = shadeCol and H.shirt_d or H.shirt end
        c:px(x, y, col)
      end
    end
  end
  if v.belt then c:rect(19, 39, 2, 1, H.gold) end
  if v.collar then
    c:hl(16, 18, 31, H.white); c:hl(17, 18, 32, H.white); c:px(16, 32, H.shirt_d)
    c:hl(21, 23, 31, H.white); c:hl(21, 22, 32, H.white); c:px(23, 32, H.shirt_d)
  end
  -- tie (a simple shape without its own shading when flat)
  c:rect(19, 31, 2, 4, H.tie); c:rect(18, 35, 4, 2, H.tie); c:rect(19, 37, 2, 1, H.tie)
  if v.shade then c:px(21, 35, H.tie_d); c:px(21, 36, H.tie_d); c:px(20, 37, H.tie_d) end

  for y = 6, 31 do
    for x = 4, 35 do
      if inHead(x + 0.5, y + 0.5) then
        c:px(x, y, (v.shade and x >= 18 and not inHead(x + 1.5, y + 1.5)) and H.skin_d or H.skin)
      end
    end
  end
  for y = 0, 30 do
    for x = 2, 37 do
      if inHair(x, y) then
        local edge = v.shade and ((not inHair(x, y + 1)) or (x >= 30 and not inHair(x + 1, y)))
        c:px(x, y, edge and H.hair_d or H.hair)
      end
    end
  end
  if v.strands then for _, s in ipairs({ { 12, 11, 12 }, { 19, 12, 13 }, { 26, 10, 11 } }) do c:vl(s[1], s[2], s[3], H.hair_d) end end
  if v.shine == "full" then c:hl(12, 16, 6, H.hair_l); c:hl(10, 12, 7, H.hair_l); c:hl(17, 18, 5, H.hair_l)
  elseif v.shine == "one" then c:hl(12, 15, 6, H.hair_l) end
  if v.foreheadShadow then
    for x = 21, 32 do
      local y = hairBottom(x) + 1
      if inHead(x + 0.5, y + 0.5) then c:px(x, y, H.skin_d) end
    end
  end
  for _, p in ipairs({ { 22, 2 }, { 22, 1 }, { 23, 0 }, { 24, 0 }, { 25, 1 } }) do c:px(p[1], p[2], H.hair) end
  selout(c)
  return c
end

local function arm(left, v)
  local c = canvas(40, 46)
  local cx = left and 9 or 31
  for y = 33, 39 do
    for x = cx - 4, cx + 4 do
      if inEll(x + 0.5, y + 0.5, cx, 36.5, 2.6, 2.6) then c:px(x, y, (v.shade and x >= cx and y >= 37) and H.skin_d or H.skin) end
    end
  end
  selout(c)
  return c
end

-- ---------------------------------------------------------------- faces (24 x 10; eyes at cols 5..7 / 15..17, rows 2..5)
local function face(v, expr)
  local c = canvas(24, 10, 0)
  local ink = H.ink
  if expr ~= "shocked" or true then c:hl(1, 3, 5, H.blush); c:hl(19, 21, 5, H.blush) end
  if expr == "calm" then
    for _, x in ipairs({ 5, 15 }) do
      if v.eyes == "big" then
        c:rect(x, 2, 3, 4, ink); c:px(x, 3, H.white); c:px(x + 1, 5, H.ink_l)
      elseif v.eyes == "dot" then
        c:rect(x + 1, 3, 2, 2, ink)
      else -- pill
        c:rect(x + 1, 2, 2, 3, ink)
      end
    end
    if v.eyes == "pill" and not v.keepMouth then c:hl(11, 12, 8, H.mouth)
    else c:px(10, 7, H.mouth); c:px(13, 7, H.mouth); c:hl(11, 12, 8, H.mouth) end
  elseif expr == "shocked" then
    for _, x in ipairs({ 5, 15 }) do c:rect(x + 1, 3, 2, 2, ink) end
    c:rect(11, 6, 2, 1, H.mouth_in); c:rect(10, 7, 4, 2, H.mouth_in); c:rect(11, 9, 2, 1, H.mouth_in)
    c:vl(20, 0, 1, H.sweat); c:hl(20, 21, 2, H.sweat)
  elseif expr == "happy" then
    for _, x in ipairs({ 5, 15 }) do c:px(x, 4, ink); c:px(x + 1, 3, ink); c:px(x + 2, 4, ink) end
    if v.eyes == "pill" and not v.keepMouth then c:hl(10, 13, 7, H.mouth_in)
    else c:hl(10, 13, 7, H.mouth); c:hl(11, 12, 8, H.tongue) end
  end
  return c
end

-- ---------------------------------------------------------------- sheet

local function composite(v, expr)
  local img = Image(42, 48, ColorMode.RGB)
  img:clear(CLEAR)
  img:drawImage(base(v).img, Point(0, 0))
  img:drawImage(arm(true, v).img, Point(0, 0))
  img:drawImage(arm(false, v).img, Point(0, 0))
  img:drawImage(face(v, expr).img, Point(1 + 8, 1 + 16))
  return img
end

local function loadImage(path)
  if not path then return nil end
  local spr = app.open(path)
  if not spr then return nil end
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  img:drawSprite(spr, 1)
  spr:close()
  return img
end
local room, bed, stand = loadImage(app.params["room"]), loadImage(app.params["bed"]), loadImage(app.params["stand"])
local function put(dst, img, x, y, ox, oy)
  dst:drawImage(img, Point(math.floor(160 + x * 16 - img.width / 2 + 0.5) - ox, math.floor(87 - y * 16 - img.height / 2 + 0.5) - oy))
end

local CROP = { x = 92, y = 96, w = 100, h = 78 }
local exprs = { "calm", "shocked", "happy" }
local CELL = 46
local rowH = CROP.h + 6
local SW = 12 + CROP.w + 6 + CELL * #exprs + 2
local sheet = Image(SW, rowH * #VARIANTS + 4, ColorMode.RGB)
sheet:clear(C"e3ddee")
for i, v in ipairs(VARIANTS) do
  local y0 = 4 + (i - 1) * rowH
  local d = canvas(3, 5, 0); d:text(0, 0, v.label, INK_OUT)
  sheet:drawImage(lib.scaled(d.img, 2), Point(2, y0 + 4))
  local scene = Image(CROP.w, CROP.h, ColorMode.RGB)
  if room then scene:drawImage(room, Point(-CROP.x, -CROP.y)) else scene:clear(C"dcd4f2") end
  if bed then put(scene, bed, -4.5, -3.0, CROP.x, CROP.y) end
  if stand then put(scene, stand, 1.6, -3.4, CROP.x, CROP.y) end
  put(scene, composite(v, "calm"), -1.3, -2.3 - 7 / 16, CROP.x, CROP.y)
  sheet:drawImage(scene, Point(12, y0))
  for j, e in ipairs(exprs) do
    local img = composite(v, e)
    sheet:drawImage(img, Point(12 + CROP.w + 6 + (j - 1) * CELL, y0 + CROP.h - img.height - 2))
  end
end
lib.scaled(sheet, 4):saveAs(outPath)
print("saved " .. outPath)
