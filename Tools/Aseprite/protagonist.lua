-- The protagonist: an oblivious office worker. Big round head (about 1.6x the body), tall dot eyes set low,
-- a fringe of four rounded locks, a tiny leg-less body in a white shirt and red tie.
-- Hair, body and faces are placed pixel by pixel (tables / maps) rather than generic shapes.
-- Separate parts so Protagonist.cs can keep animating the rig (breathing, blinking, bouncing walk,
-- reactions, lying in bed, held props):
--
--   Hero_Base      head, hair, body (no hands)
--   Hero_ArmL/R    the two little round hands, hidden while that hand holds something
--   Hero_Face_*    one sprite per expression (24 x 10, no outline, sits on the head)
--   Hero_Held_*    props in a hand (toothbrush, toast, watch, keyboard, mug, pointer, tie)
--
-- Scale: 16 px = 1 Unity unit (same as the morning art). Base and hands share one 40 x 46 canvas.
-- Rig layout (keep Protagonist.cs in sync):
--   base canvas centre = local (0, -7/16)  -> body bottom at about y = -1.875
--   face canvas centre = 2 px above it     -> local (0, -5/16)
--   right eye ~ (0.3, -0.2), mouth ~ (0, -0.47), hands ~ (+-0.69, -1.28)
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir> [--script-param preview=<dir>] --script protagonist.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas
local PPU = 16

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

local function inEll(x, y, cx, cy, rx, ry)
  local dx, dy = (x - cx) / rx, (y - cy) / ry
  return dx * dx + dy * dy <= 1
end

-- Selective outline (shared house style, see pixel_lib.lua).
local function selout(c) c:selout(INK_OUT) end

-- ---------------------------------------------------------------- base (40 x 46, axis between cols 19 and 20)

local function inHead(x, y) return inEll(x, y, 20, 18.5, 15, 12) end
local function inCap(x, y) return inEll(x, y, 20, 14.5, 16.5, 12) end
-- last hair row of the fringe for cols 7..32: four rounded locks
local FRINGE = {
  [7] = 14, [8] = 15, [9] = 16, [10] = 16, [11] = 15, [12] = 13,
  [13] = 13, [14] = 15, [15] = 16, [16] = 17, [17] = 17, [18] = 16, [19] = 14,
  [20] = 13, [21] = 14, [22] = 16, [23] = 16, [24] = 16, [25] = 15, [26] = 13,
  [27] = 12, [28] = 13, [29] = 14, [30] = 15, [31] = 16, [32] = 17,
}
local SIDES = { [4] = 22, [5] = 25, [6] = 26, [33] = 25, [34] = 23, [35] = 20 }
local function hairBottom(x) return FRINGE[x] or SIDES[x] or ((x < 4 or x > 35) and 18 or 30) end
local function inHair(x, y) return inCap(x + 0.5, y + 0.5) and y <= hairBottom(x) end

local BODY = {
  [29] = { 13, 26 }, [30] = { 12, 27 },
  [31] = { 11, 28 }, [32] = { 11, 28 }, [33] = { 11, 28 }, [34] = { 11, 28 }, [35] = { 11, 28 }, [36] = { 11, 28 },
  [37] = { 11, 28 }, [38] = { 11, 28 }, [39] = { 11, 28 }, [40] = { 11, 28 }, [41] = { 11, 28 }, [42] = { 11, 28 },
  [43] = { 12, 27 }, [44] = { 13, 26 }, [45] = { 15, 24 },
}
local function inBody(x, y) local r = BODY[y]; return r ~= nil and x >= r[1] and x <= r[2] end

-- Pajamas (morning rooms): striped top with a round collar and buttons, elastic waistband, matching bottoms.
-- Colourways for the candidate preview; PJ is the one exported.
local PJ_COLORS = {
  blue = { base = C"9ec4f0", light = C"d6e8ff", dark = C"7598d2" },
  pink = { base = C"f5aabd", light = C"ffd9e2", dark = C"d27d98" },
  mint = { base = C"9fdcc0", light = C"d4f5e4", dark = C"6fb497" },
}
local PJ = PJ_COLORS[app.params["pj"] or "pink"]

local function pajamas(c, pj)
  for y = 29, 45 do
    for x = 11, 28 do
      if inBody(x, y) then
        local col
        if x >= BODY[y][2] - 1 or y == 45 then col = pj.dark
        elseif y == 39 then col = pj.dark                                 -- elastic waistband
        elseif y == 38 then col = pj.base                                 -- hem of the top
        elseif x % 4 == 2 then col = pj.light                             -- stripes
        else col = pj.base end
        c:px(x, y, col)
      end
    end
  end
  for x = 12, 26, 2 do c:px(x, 39, pj.base) end                           -- waistband ruching
  -- round collar either side of a small V of skin, and a button placket
  -- (the chin covers row 31, so the collar starts at row 32)
  c:hl(14, 18, 32, H.white); c:hl(16, 18, 33, H.white); c:px(15, 33, pj.dark)
  c:hl(21, 25, 32, H.white); c:hl(21, 23, 33, H.white); c:px(24, 33, pj.dark)
  c:hl(19, 20, 32, H.skin); c:px(19, 33, H.skin); c:px(20, 33, H.skin_d)
  c:vl(20, 34, 38, pj.dark)
  for _, y in ipairs({ 35, 37 }) do c:px(19, y, H.white) end
end

local function base(pj)
  local c = canvas(40, 46)
  if pj then pajamas(c, pj) else
  for y = 29, 45 do
    for x = 11, 28 do
      if inBody(x, y) then
        local col
        if y >= 40 then col = (x >= BODY[y][2] - 1 or y == 45) and H.pants_d or H.pants
        elseif y == 39 then col = H.belt
        else col = (x >= BODY[y][2] - 1) and H.shirt_d or H.shirt end
        c:px(x, y, col)
      end
    end
  end
  c:rect(19, 39, 2, 1, H.gold)
  -- collar points and tie
  c:hl(16, 18, 31, H.white); c:hl(17, 18, 32, H.white); c:px(16, 32, H.shirt_d)
  c:hl(21, 23, 31, H.white); c:hl(21, 22, 32, H.white); c:px(23, 32, H.shirt_d)
  c:rect(19, 31, 2, 2, H.tie)
  c:rect(19, 33, 2, 2, H.tie); c:rect(18, 35, 4, 2, H.tie); c:rect(19, 37, 2, 1, H.tie)
  c:px(21, 35, H.tie_d); c:px(21, 36, H.tie_d); c:px(20, 37, H.tie_d)
  end
  -- head: skin with a 1 px shade on the right and under the chin
  for y = 6, 31 do
    for x = 4, 35 do
      if inHead(x + 0.5, y + 0.5) then
        c:px(x, y, (x >= 18 and not inHead(x + 1.5, y + 1.5)) and H.skin_d or H.skin)
      end
    end
  end
  -- hair
  for y = 0, 30 do
    for x = 2, 37 do
      if inHair(x, y) then
        local edge = (not inHair(x, y + 1)) or (x >= 30 and not inHair(x + 1, y))
        c:px(x, y, edge and H.hair_d or H.hair)
      end
    end
  end
  for _, s in ipairs({ { 12, 11, 12 }, { 19, 12, 13 }, { 26, 10, 11 } }) do c:vl(s[1], s[2], s[3], H.hair_d) end
  c:hl(12, 16, 6, H.hair_l); c:hl(10, 12, 7, H.hair_l); c:hl(17, 18, 5, H.hair_l)
  for x = 21, 32 do
    local y = hairBottom(x) + 1
    if inHead(x + 0.5, y + 0.5) then c:px(x, y, H.skin_d) end
  end
  for _, p in ipairs({ { 22, 2 }, { 22, 1 }, { 23, 0 }, { 24, 0 }, { 25, 1 } }) do c:px(p[1], p[2], H.hair) end
  selout(c)
  return c
end

local function arm(left)
  local c = canvas(40, 46)
  local cx = left and 9 or 31
  for y = 33, 39 do
    for x = cx - 4, cx + 4 do
      if inEll(x + 0.5, y + 0.5, cx, 36.5, 2.6, 2.6) then c:px(x, y, (x >= cx and y >= 37) and H.skin_d or H.skin) end
    end
  end
  selout(c)
  return c
end

-- ---------------------------------------------------------------- faces (24 x 10, at base cols 8..31, rows 16..25)
-- Map legend: . none, E ink, e ink light, W white, B blush, M mouth, m mouth dark, P tongue, D sweat
local FACE_MAPS = {
  calm = {                     -- tall dot eyes (2 x 3)
    "........................",
    "........................",
    "......EE........EE......",
    "......EE........EE......",
    "......EE........EE......",
    ".BBB...............BBB..",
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
  alert = {                    -- the dot eyes open one pixel taller (2 x 4)
    "........................",
    "......EE........EE......",
    "......EE........EE......",
    "......EE........EE......",
    "......EE........EE......",
    ".BBB...............BBB..",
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
local FACE_COLORS = { E = H.ink, e = H.ink_l, W = H.white, B = H.blush, M = H.mouth, m = H.mouth_in, P = H.tongue, D = H.sweat }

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
local faces = {}
for k, map in pairs(FACE_MAPS) do faces[k] = face(map) end

-- ---------------------------------------------------------------- held props (each includes the hand)
local function fist(c, cx, cy, r)
  c:ell(cx, cy, r, r, H.skin)
  c:px(math.floor(cx + r * 0.5), math.floor(cy + r * 0.5), H.skin_d)
end

local held = {}

held.Toothbrush = (function()
  local c = canvas(15, 6)
  c:rect(2, 3, 9, 2, P.b)
  c:rect(0, 2, 4, 3, P.b_l)
  c:rect(0, 0, 4, 2, H.white)
  fist(c, 11.5, 3.5, 2.6)
  selout(c)
  return c
end)()

held.Bread = (function()
  local c = canvas(13, 12)
  local crust, inner = C"d08a44", C"ffe0a6"
  c:rect(0, 3, 10, 9, crust); c:ell(2.5, 3, 2.5, 2.5, crust); c:ell(7.5, 3, 3, 2.5, crust)
  c:rect(1, 4, 8, 7, inner); c:ell(2.5, 3.5, 1.5, 1.5, inner); c:ell(7.5, 3.5, 2, 1.5, inner)
  c:ell(0, 1, 2, 2, CLEAR)                                          -- bite
  fist(c, 10, 9, 2.8)
  selout(c)
  return c
end)()

held.Watch = (function()
  local c = canvas(10, 8)
  c:rect(0, 1, 3, 6, H.shirt)
  fist(c, 7, 4, 2.8)
  c:rect(3, 1, 2, 6, H.belt)
  c:rect(2, 2, 4, 4, P.g); c:rect(3, 3, 2, 2, H.white); c:px(3, 3, H.ink)
  selout(c)
  return c
end)()

held.Keyboard = (function()
  local c = canvas(20, 7)
  c:rect(0, 3, 20, 4, P.m_l); c:hl(0, 19, 6, P.m)
  for x = 1, 18, 2 do c:px(x, 4, P.m_d) end
  fist(c, 5, 2.5, 2.4); fist(c, 14, 2.5, 2.4)
  selout(c)
  return c
end)()

held.Mug = (function()
  local c = canvas(12, 11)
  c:rect(0, 2, 8, 9, P.w_l); c:rect(6, 3, 2, 8, P.w_d)
  c:rect(0, 6, 8, 2, P.r)
  c:rect(1, 1, 6, 1, C"6a3e28")
  fist(c, 9, 6, 2.8)
  selout(c)
  return c
end)()

held.Pointer = (function()
  local c = canvas(26, 5)
  c:rect(2, 2, 20, 1, P.wood_l); c:rect(0, 2, 2, 1, P.r)
  fist(c, 23, 2.5, 2.4)
  selout(c)
  return c
end)()

held.Tie = (function()
  local c = canvas(9, 16)
  c:rect(2, 1, 4, 2, H.tie)
  for y = 3, 15 do
    local half = y < 13 and math.min(2, (y - 3) // 3 + 1) or math.max(0, 2 - (y - 12))
    c:hl(4 - half, 3 + half, y, H.tie); c:px(3 + half, y, H.tie_d)
  end
  fist(c, 6, 2.5, 2.6)
  selout(c)
  return c
end)()

-- ---------------------------------------------------------------- save
local parts = {}
local function add(name, c) parts[#parts + 1] = { name, c } end
local baseC, armL, armR = base(), arm(true), arm(false)
add("Hero_Base", baseC); add("Hero_ArmL", armL); add("Hero_ArmR", armR)
add("Hero_Base_Pajamas", base(PJ))
local faceOrder = { "calm", "shocked", "happy", "asleep", "chew", "alert", "content", "whistle" }
for _, k in ipairs(faceOrder) do add("Hero_Face_" .. k:sub(1, 1):upper() .. k:sub(2), faces[k]) end
local heldOrder = { "Toothbrush", "Bread", "Watch", "Keyboard", "Mug", "Pointer", "Tie" }
for _, k in ipairs(heldOrder) do add("Hero_Held_" .. k, held[k]) end
for _, p in ipairs(parts) do lib.save(p[2], outDir, p[1]) end
print("saved " .. #parts .. " sprites to " .. outDir)

-- ---------------------------------------------------------------- preview
if not previewDir then return end

local BASE_Y, FACE_Y = -7 / 16, -5 / 16
local BW, BH = baseC.iw, baseC.ih
local function at(img, lx, ly)
  return Point(math.floor(BW / 2 + lx * PPU - img.width / 2 + 0.5), math.floor(BH / 2 - (ly - BASE_Y) * PPU - img.height / 2 + 0.5))
end

-- Same held positions as Protagonist.cs (the "busy" peak of each animation).
local poses = {
  { "calm" }, { "shocked" }, { "happy" }, { "asleep" }, { "whistle" }, { "alert" }, { "content" },
  { "chew", "Bread", 0.45, -0.55 }, { "calm", "Toothbrush", 0.55, -0.5 }, { "alert", "Watch", 0.6, -0.35 },
  { "calm", "Keyboard", 0.6, -1.25 }, { "chew", "Mug", 0.45, -0.5 }, { "calm", "Pointer", -1.15, -0.75 }, { "calm", "Tie", 0, -1.1 },
}
local CELL_W = BW + 30
local cols = 7
local sheet = Image(CELL_W * cols, (BH + 8) * 2, ColorMode.RGB)
sheet:clear(C"e3ddee")
for i, pose in ipairs(poses) do
  local img = Image(CELL_W, BH, ColorMode.RGB)
  img:clear(CLEAR)
  local ox = 15
  local function put(src, lx, ly) local p = at(src, lx, ly); img:drawImage(src, Point(p.x + ox, p.y)) end
  put(baseC.img, 0, BASE_Y)
  local hx = pose[3]
  if not (hx and hx < -0.2) then put(armL.img, 0, BASE_Y) end
  if not (hx and hx >= -0.2) then put(armR.img, 0, BASE_Y) end
  put(faces[pose[1]].img, 0, FACE_Y)
  if pose[2] then put(held[pose[2]].img, pose[3], pose[4]) end
  sheet:drawImage(img, Point(((i - 1) % cols) * CELL_W, ((i - 1) // cols) * (BH + 8) + 4))
end
lib.scaled(sheet, 4):saveAs(previewDir .. "/hero_sheet.png")

-- Pajama colourways on the three morning room colours (bedroom, bathroom, kitchen), suit first for reference.
local ways = { false, PJ_COLORS.blue, PJ_COLORS.pink, PJ_COLORS.mint }
local walls = { C"d9d2f0", C"cdeaf2", C"f6e4c2" }
local pjSheet = Image(CELL_W * #ways, (BH + 8) * #walls, ColorMode.RGB)
for r, wall in ipairs(walls) do
  for i, way in ipairs(ways) do
    local img = Image(CELL_W, BH + 8, ColorMode.RGB)
    img:clear(wall)
    local ox, oy = 15, 4
    local function put(src, lx, ly) local p = at(src, lx, ly); img:drawImage(src, Point(p.x + ox, p.y + oy)) end
    put(base(way or nil).img, 0, BASE_Y); put(armL.img, 0, BASE_Y); put(armR.img, 0, BASE_Y)
    put(faces[r == 1 and "asleep" or "calm"].img, 0, FACE_Y)
    pjSheet:drawImage(img, Point((i - 1) * CELL_W, (r - 1) * (BH + 8)))
  end
end
lib.scaled(pjSheet, 4):saveAs(previewDir .. "/hero_pajamas.png")
print("preview in " .. previewDir)
