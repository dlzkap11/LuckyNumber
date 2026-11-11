-- Protagonist redesign (v2): big round head (about 1.6x the body), big sparkly eyes set low, a fringe of
-- four rounded locks, a tiny leg-less body. Hair and faces are specified pixel by pixel (tables / maps)
-- instead of generic shapes, so every curve is placed by hand.
--
-- Canvas: 40 x 46 content at 16 px per unit (2.9 units tall). This script only renders a preview sheet;
-- the chosen look is then moved into protagonist.lua.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<png> --script-param room=<Room_Bedroom.aseprite> --script-param bed=<Prop_Bed.aseprite> --script-param stand=<Prop_Nightstand.aseprite> --script hero_v2.lua

local outPath = app.params["out"]
assert(outPath, "missing --script-param out=<png>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas

local INK_OUT = C"2a1a28"
local K = {
  skin = C"ffe2cc", skin_d = C"f6b99c",
  ink = C"2e1d2b", ink_l = C"6a4a7a", white = C"ffffff",
  blush = C"ff9fa0", mouth = C"c2475c", mouth_in = C"8a2c44", tongue = C"ff8fa3", sweat = C"8fd8ff",
  shirt = C"ffffff", shirt_d = C"d3d8ea",
  tie = C"ec4a5f", tie_d = C"ae2f4b",
  belt = C"5a3a2a", gold = C"f4c64e",
}

local VARIANTS = {
  { name = "brown", hair = { C"6b4434", C"4a2c24", C"a06a4c" }, bottom = { C"3f5291", C"2c3a6c" }, top = "shirt" },
  { name = "black", hair = { C"3a3446", C"241f2e", C"625a78" }, bottom = { C"3f5291", C"2c3a6c" }, top = "vest" },
  { name = "honey", hair = { C"b8763e", C"86512a", C"e0a364" }, bottom = { C"4a5568", C"343c4c" }, top = "shirt" },
}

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

-- ---------------------------------------------------------------- tables (content coords, 40 x 46)

-- Head (skin): cols 5..34, rows 7..30, axis between cols 19 and 20.
local function inHead(x, y) return inEll(x, y, 20, 18.5, 15, 12) end

-- Hair: the cap is an ellipse; its lower edge is set per column.
local function inCap(x, y) return inEll(x, y, 20, 14.5, 16.5, 12) end
-- last hair row of the fringe for cols 7..32: four rounded locks
local FRINGE = {
  [7] = 14, [8] = 15, [9] = 16, [10] = 16, [11] = 15, [12] = 13,
  [13] = 13, [14] = 15, [15] = 16, [16] = 17, [17] = 17, [18] = 16, [19] = 14,
  [20] = 13, [21] = 14, [22] = 16, [23] = 16, [24] = 16, [25] = 15, [26] = 13,
  [27] = 12, [28] = 13, [29] = 14, [30] = 15, [31] = 16, [32] = 17,
}
-- side hair framing the face: last row per column
local SIDES = { [4] = 22, [5] = 25, [6] = 26, [33] = 25, [34] = 23, [35] = 20 }

local function hairBottom(x)
  return FRINGE[x] or SIDES[x] or (x < 4 and 18 or (x > 35 and 18 or 30))
end
local function inHair(x, y) -- x, y are integer pixel coords
  return inCap(x + 0.5, y + 0.5) and y <= hairBottom(x)
end

-- Body: per-row column ranges.
local BODY = {
  [29] = { 13, 26 }, [30] = { 12, 27 },
  [31] = { 11, 28 }, [32] = { 11, 28 }, [33] = { 11, 28 }, [34] = { 11, 28 }, [35] = { 11, 28 }, [36] = { 11, 28 },
  [37] = { 11, 28 }, [38] = { 11, 28 }, [39] = { 11, 28 }, [40] = { 11, 28 }, [41] = { 11, 28 }, [42] = { 11, 28 },
  [43] = { 12, 27 }, [44] = { 13, 26 }, [45] = { 15, 24 },
}
local function inBody(x, y) local r = BODY[y]; return r ~= nil and x >= r[1] and x <= r[2] end

-- ---------------------------------------------------------------- base

local function base(v)
  local c = canvas(40, 46)
  local hair, hairD, hairL = v.hair[1], v.hair[2], v.hair[3]
  local nv, nvD = v.bottom[1], v.bottom[2]

  -- body
  for y = 29, 45 do
    for x = 11, 28 do
      if inBody(x, y) then
        local col
        if y >= 40 then col = (x >= BODY[y][2] - 1 or y == 45) and nvD or nv
        elseif y == 39 then col = K.belt
        else col = (x >= BODY[y][2] - 1) and K.shirt_d or K.shirt end
        c:px(x, y, col)
      end
    end
  end
  c:rect(19, 39, 2, 1, K.gold)
  if v.top == "vest" then
    -- knitted vest over the shirt: V opening down to row 37
    for y = 31, 38 do
      for x = 11, 28 do
        local open = math.abs(x + 0.5 - 20) <= math.max(0, 3.5 - (y - 31) * 0.5)
        if inBody(x, y) and not open then c:px(x, y, (x >= BODY[y][2] - 1) and nvD or nv) end
      end
    end
    for y = 33, 38, 2 do c:px(13, y, nvD) end
  end
  -- collar points and tie
  c:hl(16, 18, 31, K.white); c:hl(17, 18, 32, K.white); c:px(16, 32, K.shirt_d)
  c:hl(21, 23, 31, K.white); c:hl(21, 22, 32, K.white); c:px(23, 32, K.shirt_d)
  c:rect(19, 31, 2, 2, K.tie)
  c:rect(19, 33, 2, 2, K.tie); c:rect(18, 35, 4, 2, K.tie); c:rect(19, 37, 2, 1, K.tie)
  c:px(21, 35, K.tie_d); c:px(21, 36, K.tie_d); c:px(20, 37, K.tie_d)

  -- head: skin with a 1 px shade on the right and under the chin
  for y = 6, 31 do
    for x = 4, 35 do
      if inHead(x + 0.5, y + 0.5) then
        local shade = not inHead(x + 1.5, y + 1.5) and (x >= 18)
        c:px(x, y, shade and K.skin_d or K.skin)
      end
    end
  end
  -- hair
  for y = 0, 30 do
    for x = 2, 37 do
      if inHair(x, y) then
        local edge = (not inHair(x, y + 1)) or (x >= 30 and not inHair(x + 1, y))
        c:px(x, y, edge and hairD or hair)
      end
    end
  end
  -- separations between the locks (short strands going up from each gap)
  for _, s in ipairs({ { 12, 11, 12 }, { 19, 12, 13 }, { 26, 10, 11 } }) do c:vl(s[1], s[2], s[3], hairD) end
  -- shine: a soft arc of light on the crown
  c:hl(12, 16, 6, hairL); c:hl(10, 12, 7, hairL); c:hl(17, 18, 5, hairL)
  -- the hair's shadow on the forehead, on the side away from the light
  for x = 21, 32 do
    local y = hairBottom(x) + 1
    if inHead(x + 0.5, y + 0.5) then c:px(x, y, K.skin_d) end
  end
  -- cowlick
  for _, p in ipairs({ { 22, 2 }, { 22, 1 }, { 23, 0 }, { 24, 0 }, { 25, 1 } }) do c:px(p[1], p[2], hair) end
  selout(c)
  return c
end

local function hand(left)
  local c = canvas(40, 46)
  local cx = left and 9 or 31
  for y = 33, 39 do for x = cx - 4, cx + 4 do
    if inEll(x + 0.5, y + 0.5, cx, 36.5, 2.6, 2.6) then c:px(x, y, (x >= cx and y >= 37) and K.skin_d or K.skin) end
  end end
  selout(c)
  return c
end

-- ---------------------------------------------------------------- faces (24 x 10, at base cols 8..31, rows 16..25)
-- Map legend: . none, E ink, e ink light, W white, B blush, M mouth, m mouth dark, P tongue, D sweat
local FACES = {
  calm = {
    "........................",
    "........................",
    ".....EEE.......EEE......",
    ".....WEE.......WEE......",
    ".....EEE.......EEE......",
    ".BBB.EeE.......EeE.BBB..",
    "........................",
    "..........M..M..........",
    "...........MM...........",
    "........................",
  },
  shocked = {
    "....................D...",
    ".....EE........EE..DD...",
    "....................DD..",
    ".....EE........EE.......",
    ".....EE........EE.......",
    ".BBB...............BBB..",
    "...........mm...........",
    "..........mmmm..........",
    "..........mmmm..........",
    "...........mm...........",
  },
  happy = {
    "........................",
    "........................",
    "........................",
    "......E.........E.......",
    ".....E.E.......E.E......",
    ".BBB...............BBB..",
    "........................",
    "..........MMMM..........",
    "...........PP...........",
    "........................",
  },
  asleep = {
    "........................",
    "........................",
    "........................",
    "........................",
    ".....E.E.......E.E......",
    ".BBB..E.........E..BBB..",
    "........................",
    "........................",
    "............M...........",
    "........................",
  },
  chew = {
    "........................",
    "........................",
    "........................",
    "........................",
    ".....EEE.......EEE......",
    ".BBB...............BBB..",
    "........................",
    "...........mm...........",
    "...........mm.......B...",
    "........................",
  },
  alert = {
    "........................",
    "........................",
    ".....EEE.......EEE......",
    ".....EEW.......EEW......",
    ".....EEE.......EEE......",
    ".BBB.EEE.......EEE.BBB..",
    "........................",
    "........................",
    "...........MM...........",
    "........................",
  },
  content = {
    "........................",
    "........................",
    "........................",
    "......E.........E.......",
    ".....E.E.......E.E......",
    ".BBB...............BBB..",
    "........................",
    "..........M..M..........",
    "...........MM...........",
    "........................",
  },
  whistle = {
    "........................",
    "........................",
    "........................",
    "........................",
    ".....EEE.......EEE......",
    ".BBB...............BBB..",
    "........................",
    ".............mm.........",
    ".............mm.........",
    "........................",
  },
}
local FACE_COLORS = { E = K.ink, e = K.ink_l, W = K.white, B = K.blush, M = K.mouth, m = K.mouth_in, P = K.tongue, D = K.sweat }

local function face(map)
  local c = canvas(24, 10, 0)
  for y, row in ipairs(map) do
    for x = 1, #row do
      local col = FACE_COLORS[row:sub(x, x)]
      if col then c:px(x - 1, y - 1, col) end
    end
  end
  return c
end

-- ---------------------------------------------------------------- compose

local function composite(v, faceName, showLeft, showRight)
  local img = Image(42, 48, ColorMode.RGB)
  img:clear(CLEAR)
  img:drawImage(base(v).img, Point(0, 0))
  if showLeft ~= false then img:drawImage(hand(true).img, Point(0, 0)) end
  if showRight ~= false then img:drawImage(hand(false).img, Point(0, 0)) end
  img:drawImage(face(FACES[faceName]).img, Point(1 + 8, 1 + 16))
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

-- world (units) -> room pixel; room is 320 x 174 with its centre at (160, 87)
local function wx(x) return 160 + x * 16 end
local function wy(y) return 87 - y * 16 end
local function put(dst, img, x, y, ox, oy) dst:drawImage(img, Point(math.floor(wx(x) - img.width / 2 + 0.5) - ox, math.floor(wy(y) - img.height / 2 + 0.5) - oy)) end

local CROP = { x = 40, y = 70, w = 176, h = 104 }
local exprs = { "calm", "shocked", "happy", "asleep", "alert", "chew" }
local CELL = 46
local SW = CROP.w + 8 + CELL * 3 + 4
local rowH = CROP.h + 8
local sheet = Image(SW, rowH * #VARIANTS + 4, ColorMode.RGB)
sheet:clear(C"e3ddee")

for i, v in ipairs(VARIANTS) do
  local y0 = 4 + (i - 1) * rowH
  local scene = Image(CROP.w, CROP.h, ColorMode.RGB)
  if room then scene:drawImage(room, Point(-CROP.x, -CROP.y)) else scene:clear(C"dcd4f2") end
  if bed then put(scene, bed, -4.5, -3.0, CROP.x, CROP.y) end
  if stand then put(scene, stand, 1.6, -3.4, CROP.x, CROP.y) end
  -- standing at the hero spot; the rig canvas centre is at local (0, -7/16)
  put(scene, composite(v, i == 2 and "happy" or "calm"), -1.3, -2.3 - 7 / 16, CROP.x, CROP.y)
  sheet:drawImage(scene, Point(4, y0))
  for j, e in ipairs(exprs) do
    local img = composite(v, e)
    local col, row = (j - 1) % 3, (j - 1) // 3
    sheet:drawImage(img, Point(CROP.w + 8 + col * CELL, y0 + row * 52))
  end
end
lib.scaled(sheet, 4):saveAs(outPath)
print("saved " .. outPath)
