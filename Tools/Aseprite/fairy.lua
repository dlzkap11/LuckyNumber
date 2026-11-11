-- The luck fairy (the player's cursor): a glowing orb of clover-green light with two pairs of see-through
-- wings and a small face that changes with the result of each jinx. The orb centre is the click point, so
-- every part is drawn on the same 26 x 24 canvas with the orb centred. House style: 16 px per unit.
--
--   Fairy_Up / Fairy_Down   the body (orb + wings, no face) in two wing frames; the cursor flaps between them
--   Fairy_Glow              a soft pixel halo drawn behind the fairy (no outline)
--   Fairy_Face_*            Calm, Happy, Sad, Oops; drawn over the body
--
-- --script-param candidates=1 renders the comparison sheet of the design candidates (A..F) instead.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir> [--script-param preview=<dir>] --script fairy.lua
--   Aseprite.exe -b --script-param candidates=1 --script-param out=<png> --script-param room=<Room_Bedroom.aseprite>
--                --script-param hero=<Hero_Base.aseprite> --script fairy.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local CLEAR, C, mix, P, canvas = lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas

local F = {
  skin = C"ffe6d4", skin_d = C"f7c2a6",
  leaf = C"5cc46a", leaf_d = C"3e9a50", leaf_l = C"8ee08c",
  dress = C"f4fff0", dress_d = C"cfe8cc",
  wing = C("d6f6ff", 200), wing_l = C("ffffff", 220), wing_d = C("9fd8ee", 210),
  orb = C"d8ff8a", orb_d = C"a6e05c", orb_l = C"f6ffd6",
  star = C"ffe066", star_d = C"f0b83a", star_l = C"fff6bf",
  ink = C"2e1d2b", blush = C"ffa3a8",
  glow = C("c8ff9a", 70), glow_in = C("e6ffc8", 110),
}

local function inEll(x, y, cx, cy, rx, ry)
  local dx, dy = (x - cx) / rx, (y - cy) / ry
  return dx * dx + dy * dy <= 1
end

-- Two translucent wings behind the body. `up` raises them.
local function wings(c, cx, cy, up, span)
  span = span or 1
  for _, s in ipairs({ -1, 1 }) do
    local wx = cx + s * 5.5 * span
    if up then
      c:ell(wx, cy - 3.5, 3.6 * span, 4.2, F.wing)
      c:ell(wx - s * 0.5, cy - 4.5, 1.6, 1.8, F.wing_l)
    else
      c:ell(wx + s * 0.5, cy + 0.5, 4.2 * span, 2.6, F.wing)
      c:ell(wx, cy, 1.8, 1.2, F.wing_l)
    end
  end
end

local function face(c, cx, cy)
  c:rect(math.floor(cx) - 2, math.floor(cy), 1, 2, F.ink); c:rect(math.floor(cx) + 2, math.floor(cy), 1, 2, F.ink)
  c:px(math.floor(cx) - 4, math.floor(cy) + 2, F.blush); c:px(math.floor(cx) + 4, math.floor(cy) + 2, F.blush)
end

local DESIGNS = {}

-- A. A tiny clover fairy: round head with a four-leaf-clover cap, a little leaf dress.
DESIGNS.A = function(up)
  local c = canvas(22, 22)
  wings(c, 11, 12, up)
  -- dress
  c:shape(function(x, y) return y >= 15 and y <= 20 and math.abs(x - 11) <= 1.5 + (y - 15) * 0.6 end, F.dress)
  c:shape(function(x, y)
    local half = 1.5 + (y - 15) * 0.6
    return y >= 15 and y <= 20 and x - 11 <= half and x - 11 > half - 1.5
  end, F.dress_d)
  c:hl(8, 13, 20, F.leaf_l)
  -- head
  c:ell(11, 10.5, 5.3, 5, F.skin)
  c:shape(function(x, y) return inEll(x, y, 11, 10.5, 5.3, 5) and not inEll(x + 1, y + 1, 11, 10.5, 5.3, 5) end, F.skin_d)
  -- clover cap: three leaves over the head plus a stem
  for _, l in ipairs({ { 7.5, 6.5 }, { 11, 4.8 }, { 14.5, 6.5 } }) do c:ell(l[1], l[2], 2.8, 2.3, F.leaf) end
  c:shape(function(x, y) return inEll(x, y, 11, 10.5, 5.3, 5) and y < 8.5 end, F.leaf)
  c:hl(9, 11, 4, F.leaf_l); c:px(6, 6, F.leaf_l)
  c:hl(7, 14, 8, F.leaf_d)
  c:vl(11, 1, 3, F.leaf_d); c:px(12, 1, F.leaf_d)
  face(c, 11, 10)
  c:selout()
  return c
end

-- B. A glowing wisp: a round light with a tiny face and a sprout.
DESIGNS.B = function(up)
  local c = canvas(22, 22)
  wings(c, 11, 12, up, 0.9)
  c:ell(11, 12, 6, 6, F.orb)
  c:shape(function(x, y) return inEll(x, y, 11, 12, 6, 6) and not inEll(x + 1.5, y + 1.5, 11, 12, 6, 6) end, F.orb_d)
  c:ell(9, 10, 2, 1.6, F.orb_l)
  c:vl(11, 4, 6, F.leaf_d); c:ell(9.3, 4, 1.8, 1.1, F.leaf); c:ell(12.8, 3.5, 1.8, 1.1, F.leaf)
  face(c, 11, 12)
  c:selout()
  return c
end

-- C. A star fairy: a chubby five-point star with a face.
DESIGNS.C = function(up)
  local c = canvas(22, 22)
  wings(c, 11, 12, up)
  local cx, cy = 11, 12
  local function inStar(x, y)
    local dx, dy = x - cx, y - cy
    local a = math.atan(dy, dx) + math.pi / 2
    local r = math.sqrt(dx * dx + dy * dy)
    local k = (math.cos(5 * a) + 1) / 2
    return r <= 4.6 + k * 3.6
  end
  c:shape(inStar, F.star)
  c:shape(function(x, y) return inStar(x, y) and not inStar(x + 1.2, y + 1.2) end, F.star_d)
  c:ell(9, 10, 1.8, 1.4, F.star_l)
  face(c, 11, 12)
  c:selout()
  return c
end

-- ---------------------------------------------------------------- light-orb fairies (D, E, F)
-- A glowing orb of clover-green light with two pairs of large, see-through wings. Being a light source it
-- has no dark outline: light rims separate it from the background instead.
local W = 26                 -- canvas 26 x 24, orb centre at (13, 12)
local OX, OY = 13, 12

local L = {
  core = C"ffffff", inner = C"f2ffd8", ring = C"d4ff8c", rim = C"8fd65a",
  wing = C("eefcff", 165), wing_rim = C("b8eeff", 235), wing_vein = C("ffffff", 200),
}

local function inRotEll(x, y, cx, cy, rx, ry, deg)
  local a = math.rad(deg)
  local dx, dy = x - cx, y - cy
  local u = dx * math.cos(a) + dy * math.sin(a)
  local v = -dx * math.sin(a) + dy * math.cos(a)
  return (u / rx) ^ 2 + (v / ry) ^ 2 <= 1
end

-- One wing: translucent fill, a brighter rim and a vein toward the body.
local function wing(c, cx, cy, rx, ry, deg)
  local function inW(x, y) return inRotEll(x, y, cx, cy, rx, ry, deg) end
  c:shape(inW, L.wing)
  c:shape(function(x, y) return inW(x, y) and not inRotEll(x, y, cx, cy, rx - 1.2, ry - 1.2, deg) end, L.wing_rim)
  c:line(math.floor(OX + (cx - OX) * 0.35), math.floor(OY + (cy - OY) * 0.35), math.floor(cx), math.floor(cy), L.wing_vein)
end

local function orbWings(c, up)
  for _, s in ipairs({ -1, 1 }) do
    if up then
      wing(c, OX + s * 6.5, OY - 5, 5.8, 3, s * -35)            -- upper pair raised
      wing(c, OX + s * 5, OY + 3.5, 3.6, 2, s * 30)             -- lower pair
    else
      wing(c, OX + s * 7.5, OY - 1, 6, 2.6, s * -8)             -- upper pair swept out
      wing(c, OX + s * 5, OY + 4.5, 3.4, 1.8, s * 45)           -- lower pair tucked down
    end
  end
end

local function orb(c)
  -- concentric rings share one centre so the edge steps evenly; the bright core sits toward the light
  c:ell(OX, OY, 5.5, 5.5, L.rim)
  c:ell(OX, OY, 4.5, 4.5, L.ring)
  c:ell(OX - 0.5, OY - 0.5, 3.2, 3.2, L.inner)
  c:ell(OX - 1, OY - 1, 1.6, 1.6, L.core)
end

-- D. Pure light: no face, like a wisp you see out of the corner of your eye.
DESIGNS.D = function(up)
  local c = canvas(W, 24)
  orbWings(c, up)
  orb(c)
  return c
end

-- E. The same light with a tiny clover sprout on top (ties it to the clover currency).
DESIGNS.E = function(up)
  local c = canvas(W, 24)
  orbWings(c, up)
  orb(c)
  c:vl(OX, OY - 8, OY - 6, C"4f9a3e")
  c:ell(OX - 1.8, OY - 8.3, 1.8, 1.1, C"7cc45e"); c:ell(OX + 1.8, OY - 8.8, 1.8, 1.1, C"7cc45e")
  return c
end

-- F. The light with a small, sleepy face (closest to candidate B).
DESIGNS.F = function(up)
  local c = canvas(W, 24)
  orbWings(c, up)
  orb(c)
  c:rect(OX - 2, OY, 1, 2, F.ink); c:rect(OX + 2, OY, 1, 2, F.ink)
  c:px(OX - 4, OY + 2, F.blush); c:px(OX + 4, OY + 2, F.blush)
  return c
end

local function glow()
  -- Faint light, added on top of whatever is behind (FairyGlow.mat): a checkered fringe, a soft ring and a
  -- brighter core under the orb. Kept dim so it lifts dark panels instead of covering them.
  local c = canvas(W, 24, 0)
  local light = "f2ffd8"
  c:ell(OX, OY, 11.5, 10.5, C(light, 60), function(x, y) return (math.floor(x) + math.floor(y)) % 2 == 0 end)
  c:ell(OX, OY, 8.5, 8, C(light, 38))
  c:ell(OX, OY, 6, 6, C(light, 80))
  return c
end

-- ---------------------------------------------------------------- candidates sheet
if app.params["candidates"] then
  local out = app.params["out"]
  local function loadImage(path)
    if not path then return nil end
    local spr = app.open(path)
    if not spr then return nil end
    local img = Image(spr.width, spr.height, ColorMode.RGB)
    img:drawSprite(spr, 1)
    spr:close()
    return img
  end
  local room, hero = loadImage(app.params["room"]), loadImage(app.params["hero"])
  local names = { "D", "E", "F" }
  local CROP = { x = 100, y = 60, w = 120, h = 110 }
  local ZOOM = 3
  local rowH = CROP.h + 6
  local SW = CROP.w + 10 + 3 * (30 * ZOOM + 6)
  local sheet = Image(SW, rowH * #names + 4, ColorMode.RGB)
  sheet:clear(C"e3ddee")
  local g = glow().img
  for i, n in ipairs(names) do
    local y0 = 4 + (i - 1) * rowH
    local scene = Image(CROP.w, CROP.h, ColorMode.RGB)
    if room then scene:drawImage(room, Point(-CROP.x, -CROP.y)) else scene:clear(C"dcd4f2") end
    if hero then scene:drawImage(hero, Point(math.floor(160 - 1.3 * 16 - hero.width / 2 + 0.5) - CROP.x, math.floor(87 + (2.3 + 7 / 16) * 16 - hero.height / 2 + 0.5) - CROP.y)) end
    local f = DESIGNS[n](true).img
    local fx, fy = 70, 34
    scene:drawImage(g, Point(fx - g.width // 2, fy - g.height // 2))
    scene:drawImage(f, Point(fx - f.width // 2, fy - f.height // 2))
    sheet:drawImage(scene, Point(4, y0))
    -- zoomed frames: glow + up, up, down
    local frames = { { g, DESIGNS[n](true).img }, { DESIGNS[n](true).img }, { DESIGNS[n](false).img } }
    for j, layers in ipairs(frames) do
      local tile = Image(30, 30, ColorMode.RGB)
      tile:clear(C"b9b2c8")
      for _, l in ipairs(layers) do tile:drawImage(l, Point((30 - l.width) // 2, (30 - l.height) // 2)) end
      sheet:drawImage(lib.scaled(tile, ZOOM), Point(CROP.w + 10 + (j - 1) * (30 * ZOOM + 6), y0 + 4))
    end
  end
  lib.scaled(sheet, 3):saveAs(out)
  print("saved " .. out)
  return
end

-- ---------------------------------------------------------------- the game's fairy (design F)
-- The body (light orb + wings, no face) flaps between two frames; the face is a separate sprite on the
-- same canvas, swapped by mood, so a reaction never interrupts the flapping.
local FACE_INK, TEAR = F.ink, C"8fd8ff"

local function faceCanvas() return canvas(W, 24) end
local function blush(c) c:px(OX - 4, OY + 2, F.blush); c:px(OX + 4, OY + 2, F.blush) end

local FACES = {
  Calm = function(c)
    c:rect(OX - 2, OY, 1, 2, FACE_INK); c:rect(OX + 2, OY, 1, 2, FACE_INK); blush(c)
  end,
  Happy = function(c)          -- blocked a jinx / a lucky sign got seen: ^ ^
    for _, x in ipairs({ OX - 2, OX + 2 }) do c:px(x - 1, OY + 1, FACE_INK); c:px(x, OY, FACE_INK); c:px(x + 1, OY + 1, FACE_INK) end
    c:px(OX, OY + 3, F.blush); blush(c)
  end,
  Sad = function(c)            -- the protagonist got jinxed: droopy eyes, a tear, a little frown
    c:px(OX - 3, OY, FACE_INK); c:px(OX - 2, OY + 1, FACE_INK)
    c:px(OX + 3, OY, FACE_INK); c:px(OX + 2, OY + 1, FACE_INK)
    c:vl(OX + 2, OY + 2, OY + 3, TEAR)
    c:px(OX - 1, OY + 4, FACE_INK); c:px(OX, OY + 3, FACE_INK); c:px(OX + 1, OY + 4, FACE_INK)
  end,
  Oops = function(c)           -- blocked a lucky sign by mistake: > <  and a sweat drop
    c:px(OX - 3, OY - 1, FACE_INK); c:px(OX - 2, OY, FACE_INK); c:px(OX - 3, OY + 1, FACE_INK)
    c:px(OX + 3, OY - 1, FACE_INK); c:px(OX + 2, OY, FACE_INK); c:px(OX + 3, OY + 1, FACE_INK)
    c:hl(OX - 1, OX, OY + 3, FACE_INK)
    c:vl(OX + 5, OY - 5, OY - 4, TEAR); c:hl(OX + 4, OX + 5, OY - 3, TEAR)
    blush(c)
  end,
}

assert(outDir, "missing --script-param out=<dir>")
lib.save(DESIGNS.D(true), outDir, "Fairy_Up")
lib.save(DESIGNS.D(false), outDir, "Fairy_Down")
lib.save(glow(), outDir, "Fairy_Glow")
local faceOrder = { "Calm", "Happy", "Sad", "Oops" }
for _, name in ipairs(faceOrder) do
  local c = faceCanvas(); FACES[name](c); lib.save(c, outDir, "Fairy_Face_" .. name)
end
print("saved fairy to " .. outDir)

if previewDir then
  local g = glow().img
  local sheet = Image(4 * 34, 2 * 32, ColorMode.RGB)
  sheet:clear(C"b9b2c8")
  for i, name in ipairs(faceOrder) do
    for row, up in ipairs({ true, false }) do
      local x0, y0 = (i - 1) * 34 + 2, (row - 1) * 32 + 3
      local body = DESIGNS.D(up).img
      local f = faceCanvas(); FACES[name](f)
      sheet:drawImage(g, Point(x0 + 2, y0 + 2))
      sheet:drawImage(body, Point(x0 + 1, y0 + 1))
      sheet:drawImage(f.img, Point(x0 + 1, y0 + 1))
    end
  end
  lib.scaled(sheet, 6):saveAs(previewDir .. "/fairy_moods.png")
  print("preview in " .. previewDir)
end
