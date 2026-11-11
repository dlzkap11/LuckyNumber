-- Protagonist candidate drawn after the user's references (big hair volume wrapping a smaller face, side
-- locks falling past the cheeks, large pointed fringe locks, tall widely spaced eyes, tiny body).
-- Legs stay off (the bouncing walk moves a leg-less body). Same 40 x 46 rig canvas and face placement as
-- protagonist.lua, so it can replace the current art. Preview sheet only; the game is not touched.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<png> --script-param room=<Room_Bedroom.aseprite> --script-param bed=<Prop_Bed.aseprite> --script-param stand=<Prop_Nightstand.aseprite> --script hero_ref.lua

local outPath = app.params["out"]
assert(outPath, "missing --script-param out=<png>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.canvas

local INK_OUT = C"2a1a28"
local K = {
  skin = C"ffe4d2", skin_d = C"f6bda2",
  eye = C"4a2236", white = C"ffffff",
  blush = C"ffa3a8", mouth = C"c2475c", mouth_in = C"8a2c44", tongue = C"ff8fa3", sweat = C"8fd8ff",
  shirt = C"ffffff", shirt_d = C"d3d8ea",
  tie = C"ec4a5f", tie_d = C"ae2f4b",
  belt = C"5a3a2a", gold = C"f4c64e",
}

-- lockTip: the row where the pointed side locks end (long like the reference, or short for a boyish look)
local VARIANTS = {
  { label = "A", lockTip = 33, hair = { C"7a4a36", C"55301f", C"b47a58", C"5f3828" }, bottom = { C"3f5291", C"2c3a6c" } },
  { label = "B", lockTip = 33, hair = { C"4c3c66", C"30254a", C"7e6aa6", C"3a2e52" }, bottom = { C"3f5291", C"2c3a6c" } },
  { label = "C", lockTip = 27, hair = { C"7a4a36", C"55301f", C"b47a58", C"5f3828" }, bottom = { C"3f5291", C"2c3a6c" } },
}
local LOCK_TIP = 33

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

-- ---------------------------------------------------------------- shapes (40 x 46, axis between cols 19 and 20)

local function inFace(px, py) return inEll(px, py, 20, 22, 11.5, 10) end              -- skin, rows ~12..31
local function inMass(px, py) return inEll(px, py, 20, 15.5, 17.5, 14.5) end          -- the hair volume
-- Side locks: round at the top, tapering to a point at LOCK_TIP, curving slightly in toward the cheeks.
local function inLock(px, py)
  for _, side in ipairs({ { 7.5, 1 }, { 32.5, -1 } }) do
    local cx, inward = side[1], side[2]
    if inEll(px, py, cx, 20, 4.3, 7.5) then return true end
    if py > 20 and py <= LOCK_TIP then
      local t = (py - 20) / (LOCK_TIP - 20)
      if math.abs(px - (cx + inward * (py - 20) * 0.18)) <= 4.3 * (1 - t) ^ 0.8 then return true end
    end
  end
  return false
end

-- Fringe: big locks with pointed tips and deep gaps between them. { centre col, tip row }
local FRINGE = { { 12.5, 19 }, { 19, 20 }, { 25.5, 19.5 }, { 31, 17.5 } }
local function fringeBottom(x)
  local best = -math.huge
  for _, l in ipairs(FRINGE) do
    local d = math.abs(x + 0.5 - l[1])
    best = math.max(best, l[2] - d ^ 1.45 * 1.0)
  end
  return math.floor(best)
end

local function isHair(x, y)
  local px, py = x + 0.5, y + 0.5
  if inLock(px, py) and py > 14 then return true end
  if not inMass(px, py) then return false end
  if inFace(px, py) and y > fringeBottom(x) then return false end
  return true
end

local BODY = {
  [30] = { 15, 24 }, [31] = { 14, 25 },
  [32] = { 13, 26 }, [33] = { 13, 26 }, [34] = { 13, 26 }, [35] = { 13, 26 }, [36] = { 13, 26 }, [37] = { 13, 26 },
  [38] = { 13, 26 }, [39] = { 13, 26 }, [40] = { 13, 26 }, [41] = { 13, 26 }, [42] = { 13, 26 },
  [43] = { 14, 25 }, [44] = { 15, 24 }, [45] = { 16, 23 },
}
local function inBody(x, y) local r = BODY[y]; return r ~= nil and x >= r[1] and x <= r[2] end

-- ---------------------------------------------------------------- parts

local function base(v)
  local c = canvas(40, 46)
  local hair, hairD, hairL, hairBack = v.hair[1], v.hair[2], v.hair[3], v.hair[4]
  local nv, nvD = v.bottom[1], v.bottom[2]

  -- body
  for y = 30, 45 do
    for x = 13, 26 do
      if inBody(x, y) then
        local r = BODY[y]
        local col
        if y >= 41 then col = (x >= r[2] - 1 or y == 45) and nvD or nv
        elseif y == 40 then col = K.belt
        else col = (x >= r[2] - 1) and K.shirt_d or K.shirt end
        c:px(x, y, col)
      end
    end
  end
  c:rect(19, 40, 2, 1, K.gold)
  c:hl(17, 18, 32, K.white); c:px(17, 33, K.shirt_d)
  c:hl(21, 22, 32, K.white); c:px(22, 33, K.shirt_d)
  c:rect(19, 32, 2, 3, K.tie); c:rect(18, 35, 4, 2, K.tie); c:rect(19, 37, 2, 1, K.tie)
  c:px(21, 35, K.tie_d); c:px(21, 36, K.tie_d); c:px(20, 37, K.tie_d)

  -- face (skin), shaded on the right and under the chin
  for y = 10, 33 do
    for x = 6, 33 do
      if inFace(x + 0.5, y + 0.5) then c:px(x, y, (x >= 19 and not inFace(x + 1.5, y + 1.5)) and K.skin_d or K.skin) end
    end
  end
  -- hair: back layer (darker) behind the face sides, then the main volume
  for y = 0, 34 do
    for x = 0, 39 do
      if isHair(x, y) then
        local px, py = x + 0.5, y + 0.5
        local col = hair
        if inLock(px, py) and not inMass(px, py) then col = hairBack end
        local edge = (not isHair(x, y + 1)) or (x >= 30 and not isHair(x + 1, y))
        if edge then col = hairD end
        c:px(x, y, col)
      end
    end
  end
  -- strands: the line where each fringe lock meets the next, and the parting of the side locks
  for _, s in ipairs({ { 16, 14, 16 }, { 22, 14, 17 }, { 28, 13, 16 } }) do c:vl(s[1], s[2], s[3], hairD) end
  for y = 18, LOCK_TIP - 4 do
    if isHair(10, y) then c:px(10, y, hairD) end
    if isHair(29, y) then c:px(29, y, hairD) end
  end
  -- glossy "angel ring" across the crown, broken where the locks part
  c:hl(14, 18, 5, hairL); c:hl(21, 25, 5, hairL)
  c:hl(11, 13, 6, hairL); c:hl(26, 28, 6, hairL)
  c:hl(9, 10, 7, hairL); c:hl(29, 30, 7, hairL)
  -- the fringe casts a soft shadow on the forehead
  for x = 11, 30 do
    local y = fringeBottom(x) + 1
    if inFace(x + 0.5, y + 0.5) and not isHair(x, y) then c:px(x, y, K.skin_d) end
  end
  -- cowlick
  for _, p in ipairs({ { 22, 1 }, { 22, 0 }, { 23, -1 }, { 24, -1 } }) do c:px(p[1], p[2] + 1, hair) end
  selout(c)
  return c
end

local function arm(left)
  local c = canvas(40, 46)
  local cx = left and 11.5 or 28.5
  for y = 33, 40 do
    for x = math.floor(cx) - 3, math.floor(cx) + 3 do
      if inEll(x + 0.5, y + 0.5, cx, 37, 2.3, 2.4) then c:px(x, y, (x + 0.5 > cx and y >= 37) and K.skin_d or K.skin) end
    end
  end
  selout(c)
  return c
end

-- ---------------------------------------------------------------- faces (24 x 10 at base cols 8..31, rows 16..25)
-- Tall eyes 2 x 4 at face cols 5..6 and 16..17 (base 13..14 / 24..25), rows 5..8 (base 21..24).
local EX = { 5, 16 }
local function face(name)
  local c = canvas(24, 10, 0)
  c:hl(1, 3, 8, K.blush); c:hl(19, 21, 8, K.blush)
  if name == "calm" then
    for _, x in ipairs(EX) do c:rect(x, 5, 2, 4, K.eye) end
    c:hl(11, 12, 9, K.mouth)
  elseif name == "shocked" then
    for _, x in ipairs(EX) do c:rect(x, 6, 2, 2, K.eye) end
    c:rect(11, 8, 2, 2, K.mouth_in)
    c:vl(22, 2, 3, K.sweat); c:hl(21, 22, 4, K.sweat)
  elseif name == "happy" then
    for _, x in ipairs(EX) do c:px(x - 1, 7, K.eye); c:hl(x, x + 1, 6, K.eye); c:px(x + 2, 7, K.eye) end
    c:hl(10, 13, 9, K.mouth_in)
  elseif name == "asleep" then
    for _, x in ipairs(EX) do c:px(x - 1, 7, K.eye); c:hl(x, x + 1, 8, K.eye); c:px(x + 2, 7, K.eye) end
  end
  return c
end

-- ---------------------------------------------------------------- sheet

local function composite(v, expr)
  local img = Image(42, 48, ColorMode.RGB)
  img:clear(CLEAR)
  img:drawImage(base(v).img, Point(0, 0))
  img:drawImage(arm(true).img, Point(0, 0))
  img:drawImage(arm(false).img, Point(0, 0))
  img:drawImage(face(expr).img, Point(1 + 8, 1 + 16))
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
local exprs = { "calm", "shocked", "happy", "asleep" }
local CELL = 46
local rowH = CROP.h + 6
local sheet = Image(12 + CROP.w + 6 + CELL * #exprs + 2, rowH * #VARIANTS + 4, ColorMode.RGB)
sheet:clear(C"e3ddee")
for i, v in ipairs(VARIANTS) do
  LOCK_TIP = v.lockTip
  local y0 = 4 + (i - 1) * rowH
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
