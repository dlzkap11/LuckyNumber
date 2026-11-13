-- Interaction graphics: what the player touches and aims at while blocking jinxes. House style (16 px per
-- unit, selective outline); everything is centred on its canvas because the game places it by centre.
--
--   Ui_Cover            the fairy's glowing hand pressing down on a HOLD jinx
--   Handle_Yarn / Handle_Pinch / Handle_Coin / Handle_Mat / Handle_Finger
--                       the things the player drags (cat yarn, pinch of salt, coin, mat, elevator finger)
--   Ui_DropZone         where a dragged thing goes (corner brackets + arrow; the text chip stays in code)
--   Ui_LuckyAura        the glow around lucky signs (when the "lucky sense" upgrade highlights them)
--   Ui_GazeDot          one dot of the protagonist's gaze line (white, tinted by code from white to red)
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir> [--script-param preview=<dir> --script-param art=<Assets/Art/Aseprite dir>] --script interaction.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local CLEAR, C, mix, P, canvas = lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas

local K = {
  glove = C"e8ffc6", glove_d = C"b6ec84", glove_l = C"ffffff", glove_rim = C"8fd65a",
  leaf = C"5cc46a", leaf_d = C"3e9a50",
  yarn = C"e8607a", yarn_d = C"b8405a", yarn_l = C"ff9aac",
  skin = C"ffe2cc", skin_d = C"f6b99c",
  mat = C"c0463a", mat_d = C"8e2f28", mat_l = C"de6a58",
  zone = C"ffffff", zone_fill = C("ffffff", 55),
  aura = C("aef07a", 150), aura_l = C("e6ffc8", 210),
}

local art, order = {}, {}
local function add(name, c) art[name] = c; order[#order + 1] = name end

local function sparkle(c, x, y, col)
  c:px(x, y, col); c:px(x - 1, y, col); c:px(x + 1, y, col); c:px(x, y - 1, col); c:px(x, y + 1, col)
end

-- ---------------------------------------------------------------- cover (28 x 28)
local function cover()
  local c = canvas(28, 28)
  -- four fingers then the palm, a mitten made of the fairy's light
  for i, x in ipairs({ 7.5, 11.5, 15.5, 19.5 }) do
    local top = ({ 5, 3, 3.5, 6 })[i]
    c:capsule(x, top, x, 14, 2.1, K.glove)
  end
  c:capsule(4, 15, 7, 20, 2.2, K.glove)                                   -- thumb
  c:ell(14, 18, 9, 7.5, K.glove)
  -- soft shading on the right and bottom, a light rim on top
  c:shape(function(x, y) return c:opaque(x, y) and (not c:opaque(x + 1, y) or not c:opaque(x, y + 1)) end, K.glove_d)
  for _, x in ipairs({ 9, 13, 17 }) do c:vl(x, 8, 12, K.glove_d) end    -- finger gaps
  -- a little four-leaf clover on the palm
  for _, d in ipairs({ { 11, 15 }, { 14, 15 }, { 11, 18 }, { 14, 18 } }) do c:rect(d[1], d[2], 2, 2, K.leaf) end
  c:px(13, 17, K.leaf_d); c:px(14, 20, K.leaf_d)                           -- centre and stem
  c:selout(C"3f7a2a")
  sparkle(c, 25, 4, K.glove_l); sparkle(c, 2, 9, K.glove_l)
  return c
end

-- ---------------------------------------------------------------- drag handles (about 18 px)
local function yarn()
  local c = canvas(18, 18)
  c:ell(9, 10, 7, 7, K.yarn)
  c:shape(function(x, y) return (x - 9) ^ 2 + (y - 10) ^ 2 <= 49 and (x - 7.5) ^ 2 + (y - 8.5) ^ 2 > 36 end, K.yarn_d)
  for i = 0, 3 do c:line(4 + i * 3, 5, 6 + i * 2, 15, K.yarn_d) end
  c:line(4, 9, 14, 6, K.yarn_l); c:line(5, 13, 15, 10, K.yarn_l)
  c:line(15, 14, 17, 17, K.yarn); c:px(16, 17, K.yarn)                    -- loose thread
  c:selout()
  return c
end

local function pinch()
  local c = canvas(18, 14)
  c:ell(9, 10, 7, 3.5, P.w)
  c:ell(9, 8.5, 5, 3.5, P.w_l)
  c:ell(9, 11.5, 7, 2, P.w_d, function(_, y) return y > 11 end)
  c:selout()
  for _, g in ipairs({ { 3, 4 }, { 13, 3 }, { 16, 7 } }) do c:px(g[1], g[2], P.w_l) end
  sparkle(c, 15, 2, P.w_l)
  return c
end

local function coinHandle()
  local c = canvas(16, 16)
  c:ell(8, 8, 7, 7, P.g_d)
  c:ell(8, 7.5, 6.5, 6.5, P.g)
  c:ell(8, 7.5, 4.5, 4.5, P.g_l, function(x, y) return (x - 8) ^ 2 + (y - 7.5) ^ 2 > 12 end)
  c:rect(7, 5, 2, 5, P.g_d)
  c:px(5, 3, P.w_l); c:px(4, 4, P.w_l)
  c:selout()
  return c
end

local function matRoll()
  local c = canvas(22, 14)
  c:rect(5, 2, 16, 10, K.mat); c:hl(5, 20, 2, K.mat_l); c:hl(5, 20, 11, K.mat_d)
  for x = 8, 19, 3 do c:vl(x, 3, 10, K.mat_l) end
  c:ell(5, 7, 4.5, 5.5, K.mat_d); c:ell(5, 7, 3, 4, K.mat)              -- rolled end with a spiral
  c:ell(5, 7, 1.5, 2, K.mat_d)
  c:selout()
  return c
end

local function finger()
  -- A pointing hand seen from the BACK (like a hand cursor): the index finger stands on the left with its
  -- nail showing, the other three fingers fold away so only their knuckles show as bumps along the top,
  -- and the thumb wraps round on the left. (A lone finger up from the middle reads as a rude gesture.)
  local c = canvas(16, 20)
  local nail, nail_l, shine = C"ffc4c0", C"fff0ec", C"fff4ea"
  c:capsule(5, 2, 5, 10, 1.9, K.skin)                                      -- index finger, left of centre
  c:ell(9, 14, 5.2, 4.2, K.skin)                                           -- back of the hand
  for _, k in ipairs({ { 8.4, 9.6 }, { 10.9, 9.6 }, { 13.2, 10.6 } }) do    -- knuckles of the folded fingers
    c:ell(k[1], k[2], 1.5, 1.7, K.skin)
  end
  c:ell(3.1, 13.8, 1.5, 1.9, K.skin)                                       -- thumb wrapping round on the left
  c:shape(function(x, y) return c:opaque(x, y) and (not c:opaque(x + 1, y) or not c:opaque(x, y + 1)) end, K.skin_d)
  c:vl(9, 8, 9, K.skin_d); c:vl(12, 9, 10, K.skin_d)                       -- dips between the knuckles
  for _, p in ipairs({ { 7, 9 }, { 10, 9 }, { 12, 11 } }) do c:px(p[1], p[2], shine) end   -- knuckle shine
  c:rect(4, 2, 2, 2, nail); c:px(4, 2, nail_l)                             -- fingernail
  c:hl(4, 5, 7, K.skin_d)                                                  -- finger joint wrinkle
  c:px(4, 13, K.skin_d)                                                    -- where the thumb meets the hand
  c:rect(6, 18, 6, 2, P.w)                                                 -- a bit of white cuff
  c:selout()
  return c
end

-- ---------------------------------------------------------------- drop zone (20 x 20)
local function dropZone()
  local c = canvas(20, 20)
  c:rect(2, 2, 16, 16, K.zone_fill)
  for _, corner in ipairs({ { 0, 0, 1, 1 }, { 19, 0, -1, 1 }, { 0, 19, 1, -1 }, { 19, 19, -1, -1 } }) do
    local x, y, dx, dy = corner[1], corner[2], corner[3], corner[4]
    for i = 0, 4 do c:px(x + dx * i, y, K.zone); c:px(x + dx * i, y + dy, K.zone); c:px(x, y + dy * i, K.zone); c:px(x + dx, y + dy * i, K.zone) end
  end
  -- a little arrow pointing in
  c:hl(8, 11, 8, K.zone); c:hl(9, 10, 9, K.zone); c:rect(9, 5, 2, 3, K.zone)
  c:selout(C"4a4560")
  return c
end

-- ---------------------------------------------------------------- lucky aura (30 x 30, no outline)
local function luckyAura()
  local c = canvas(30, 30, 0)
  local function inRR(x, y, inset)
    local r = 6 - inset
    local x0, y0, x1, y1 = inset, inset, 29 - inset, 29 - inset
    if x < x0 or x > x1 + 1 or y < y0 or y > y1 + 1 then return false end
    local cx = math.max(x0 + r, math.min(x, x1 + 1 - r))
    local cy = math.max(y0 + r, math.min(y, y1 + 1 - r))
    return (x - cx) ^ 2 + (y - cy) ^ 2 <= r * r
  end
  c:shape(function(x, y) return inRR(x, y, 0) and not inRR(x, y, 3) end, K.aura)
  c:shape(function(x, y) return inRR(x, y, 1) and not inRR(x, y, 2) end, K.aura_l)
  for _, s in ipairs({ { 3, 3 }, { 26, 3 }, { 3, 26 }, { 26, 26 } }) do sparkle(c, s[1], s[2], P.w_l) end
  return c
end

local function gazeDot()
  local c = canvas(4, 4, 0)
  c:rect(1, 0, 2, 4, P.w_l); c:rect(0, 1, 4, 2, P.w_l)
  return c
end

-- ---------------------------------------------------------------- build
add("Ui_Cover", cover())
add("Handle_Yarn", yarn())
add("Handle_Pinch", pinch())
add("Handle_Coin", coinHandle())
add("Handle_Mat", matRoll())
add("Handle_Finger", finger())
add("Ui_DropZone", dropZone())
add("Ui_LuckyAura", luckyAura())
add("Ui_GazeDot", gazeDot())
for _, name in ipairs(order) do lib.save(art[name], outDir, name) end
print("saved " .. #order .. " sprites to " .. outDir)

-- ---------------------------------------------------------------- previews
if not previewDir then return end
local artDir = app.params["art"]
local function loadImage(rel)
  if not artDir then return nil end
  local spr = app.open(artDir .. "/" .. rel)
  if not spr then return nil end
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  img:drawSprite(spr, 1)
  spr:close()
  return img
end
local function tinted(img, col)
  local out = Image(img)
  for it in out:pixels() do
    local v = it()
    local a = lib.pc.rgbaA(v)
    if a > 0 then it(lib.rgba(lib.pc.rgbaR(col), lib.pc.rgbaG(col), lib.pc.rgbaB(col), a)) end
  end
  return out
end
local function put(dst, img, x, y) dst:drawImage(img, Point(math.floor(160 + x * 16 - img.width / 2 + 0.5), math.floor(87 - y * 16 - img.height / 2 + 0.5))) end

-- 1) sheet of the parts
local sheet = Image(240, 44, ColorMode.RGB)
sheet:clear(C"8f8a99")
local x = 4
for _, name in ipairs(order) do
  local img = art[name].img
  sheet:drawImage(img, Point(x, (44 - img.height) // 2))
  x = x + img.width + 6
end
lib.scaled(sheet, 4):saveAs(previewDir .. "/interaction_sheet.png")

-- 2) kitchen: salt with the pinch handle, the shoulder drop zone and the gaze line; coffee with the lucky aura
local kitchen = loadImage("Morning/Room_Kitchen.aseprite")
if kitchen then
  local room = Image(kitchen)
  local tableImg, hero = loadImage("Morning/Prop_Kitchen_Table.aseprite"), loadImage("Protagonist/Hero_Base.aseprite")
  local salt, coffee = loadImage("Morning/Jinx_Salt.aseprite"), loadImage("Morning/Jinx_Coffee.aseprite")
  if tableImg then put(room, tableImg, 3.0, -3.5) end
  if hero then put(room, hero, -0.3, -2.3 - 7 / 16) end
  -- gaze from the eye (hero spot + (0.3, -0.2)) toward the salt, 60 % of the way, white -> red
  local eye, target = { -0.3 + 0.3, -2.3 - 0.2 }, { 2.4, -1.9 }
  local dx, dy = target[1] - eye[1], target[2] - eye[2]
  local len = math.sqrt(dx * dx + dy * dy)
  local n = math.floor(len * 0.6 / 0.32)
  for i = 1, n do
    local t = i / (len / 0.32)
    local col = mix(P.w_l, C"ff4033", math.min(1, t * t * 1.6))
    put(room, tinted(art["Ui_GazeDot"].img, col), eye[1] + dx / len * 0.32 * i, eye[2] + dy / len * 0.32 * i)
  end
  put(room, art["Ui_LuckyAura"].img, 4.5, -1.9)
  if coffee then put(room, coffee, 4.5, -1.9) end
  if salt then put(room, salt, 2.4, -1.9) end
  put(room, art["Handle_Pinch"].img, 2.4 - 1.5, -1.9)
  put(room, art["Ui_DropZone"].img, -0.3 - 0.8, -2.3 - 0.7)
  lib.scaled(room, 3):saveAs(previewDir .. "/interaction_kitchen.png")
end

-- 3) bathroom: the wall clock covered by the fairy's hand; lobby: the finger handle and the "14" drop zone
local bath, lobby = loadImage("Morning/Room_Bathroom.aseprite"), loadImage("Daytime/Room_Lobby.aseprite")
if bath and lobby then
  local both = Image(320 * 2 + 4, 174, ColorMode.RGB)
  local a = Image(bath)
  local clock = loadImage("Morning/Jinx_Clock_744.aseprite")
  if clock then put(a, clock, -4.6, 2.2) end
  put(a, art["Ui_Cover"].img, -4.6, 2.2)
  local b = Image(lobby)
  local elev, btn = loadImage("Daytime/Prop_Elevator.aseprite"), loadImage("Daytime/Jinx_Elevator_13.aseprite")
  if elev then put(b, elev, 4.7, -1.4) end
  if btn then put(b, btn, 3.2, -0.6) end
  put(b, art["Handle_Finger"].img, 3.2 - 1.5, -0.6)
  put(b, art["Ui_DropZone"].img, 3.2 + 1.5, -0.6)
  both:drawImage(a, Point(0, 0)); both:drawImage(b, Point(324, 0))
  lib.scaled(both, 2):saveAs(previewDir .. "/interaction_rooms.png")
end
print("previews in " .. previewDir)
