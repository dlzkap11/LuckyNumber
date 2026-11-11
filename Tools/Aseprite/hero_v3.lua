-- Protagonist redesign (v3). Changes from v2:
--   * fluffier hair silhouette: tufts poke out of the outline, five rounded locks in the fringe, a curly cowlick
--   * bigger anime-style eyes (4 x 5) with a highlight and a lighter iris at the bottom
--   * soft mochi cheeks (slightly squarish round head)
--   * a dumpling body with short sleeved arms, so the hands no longer stick to the belly
--   * bigger: 48 x 56 content = 3.5 units tall (v2 was 2.9)
-- Everything is placed per pixel (tables and explicit coordinates). Preview sheet only.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<png> --script-param room=<Room_Bedroom.aseprite> --script-param bed=<Prop_Bed.aseprite> --script-param stand=<Prop_Nightstand.aseprite> --script hero_v3.lua

local outPath = app.params["out"]
assert(outPath, "missing --script-param out=<png>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P, canvas = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P, lib.canvas

local INK_OUT = C"2a1a28"
local K = {
  skin = C"ffe3cf", skin_d = C"f7bea2",
  ink = C"2e1d2b", iris = C"7a4e78", white = C"ffffff",
  blush = C"ff9fa3", blush_l = C"ffc4c0",
  mouth = C"b8455a", mouth_in = C"8a2c44", tongue = C"ff8fa3", sweat = C"8fd8ff",
  shirt = C"ffffff", shirt_d = C"d5daec",
  tie = C"ec4a5f", tie_d = C"ae2f4b",
  belt = C"5a3a2a", gold = C"f4c64e",
  lanyard = C"4f8fe0", badge = C"eef4ff",
}

local VARIANTS = {
  { hair = { C"6e4636", C"4a2c24", C"a8704e" }, bottom = { C"3f5291", C"2c3a6c" }, vest = false, badge = true },
  { hair = { C"3a3446", C"241f2e", C"6a6282" }, bottom = { C"3f5291", C"2c3a6c" }, vest = true, badge = false },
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

-- ---------------------------------------------------------------- shapes (content coords, 48 x 56, axis at x = 24)

local function inHead(x, y) -- mochi: a slightly squarish ellipse
  return (math.abs(x - 24) / 18) ^ 2.25 + (math.abs(y - 24) / 14.5) ^ 2.25 <= 1
end

local LOCKS = { { 12, 18.5 }, { 18, 20 }, { 24, 19 }, { 30, 20.5 }, { 36, 18 } } -- fringe lock centre col, tip row
local function fringeBottom(x)
  local best = -math.huge
  for _, l in ipairs(LOCKS) do
    local d = (x + 0.5 - l[1]) / 3.3
    best = math.max(best, l[2] - d * d * 4.2)
  end
  return math.floor(best)
end
local SIDE = { [5] = 23, [6] = 26, [7] = 27, [8] = 26, [40] = 25, [41] = 25, [42] = 23, [43] = 20 } -- short sideburns, ears stay visible

local function inHair(x, y)
  local px, py = x + 0.5, y + 0.5
  local cap = inEll(px, py, 24, 19.5, 19.5, 15.5)
  -- two small flicks at the back of the head keep the silhouette soft without looking like pigtails
  local tuft = inEll(px, py, 5, 15, 2.2, 2.8) or inEll(px, py, 43, 14, 2.2, 2.8)
  if not (cap or tuft) then return false end
  if SIDE[x] then return y <= SIDE[x] end
  if x >= 9 and x <= 39 then return y <= fringeBottom(x) end
  return true
end

local BODY = {
  [36] = { 17, 30 }, [37] = { 15, 32 }, [38] = { 14, 33 },
  [39] = { 13, 34 }, [40] = { 13, 34 }, [41] = { 13, 34 }, [42] = { 13, 34 }, [43] = { 13, 34 }, [44] = { 13, 34 },
  [45] = { 13, 34 }, [46] = { 13, 34 }, [47] = { 13, 34 }, [48] = { 13, 34 }, [49] = { 13, 34 }, [50] = { 13, 34 },
  [51] = { 14, 33 }, [52] = { 14, 33 }, [53] = { 15, 32 }, [54] = { 16, 31 }, [55] = { 18, 29 },
}
local function inBody(x, y) local r = BODY[y]; return r ~= nil and x >= r[1] and x <= r[2] end

-- ---------------------------------------------------------------- parts

local function base(v)
  local c = canvas(48, 56)
  local hair, hairD, hairL = v.hair[1], v.hair[2], v.hair[3]
  local nv, nvD = v.bottom[1], v.bottom[2]

  for y = 36, 55 do
    for x = 13, 34 do
      if inBody(x, y) then
        local r = BODY[y]
        local col
        if y >= 49 then col = (x >= r[2] - 1 or y == 55) and nvD or nv
        elseif y == 48 then col = K.belt
        else col = (x >= r[2] - 1) and K.shirt_d or K.shirt end
        c:px(x, y, col)
      end
    end
  end
  c:rect(23, 48, 2, 1, K.gold)
  if v.vest then
    for y = 38, 47 do
      for x = 13, 34 do
        local open = math.abs(x + 0.5 - 24) <= math.max(0, 4.5 - (y - 38) * 0.55)
        if inBody(x, y) and not open then c:px(x, y, (x >= BODY[y][2] - 1) and nvD or nv) end
      end
    end
    for y = 41, 47, 3 do c:px(16, y, nvD) end
  end
  -- collar + tie
  c:hl(20, 22, 37, K.white); c:hl(21, 22, 38, K.white); c:px(20, 38, K.shirt_d)
  c:hl(25, 27, 37, K.white); c:hl(25, 26, 38, K.white); c:px(27, 38, K.shirt_d)
  c:rect(23, 37, 2, 2, K.tie)
  c:rect(23, 39, 2, 2, K.tie); c:rect(22, 41, 4, 3, K.tie); c:rect(23, 44, 2, 1, K.tie)
  c:vl(25, 41, 43, K.tie_d); c:px(24, 44, K.tie_d)
  if v.badge then
    c:line(21, 39, 18, 42, K.lanyard)
    c:rect(16, 43, 4, 4, K.badge); c:hl(16, 19, 43, K.lanyard); c:px(17, 45, K.iris); c:hl(17, 18, 46, K.shirt_d)
  end

  -- ears
  for _, ex in ipairs({ 5.5, 42.5 }) do
    c:ell(ex, 27.5, 2.2, 3, K.skin)
    c:vl(math.floor(ex), 27, 28, K.skin_d)
  end
  -- head
  for y = 8, 39 do
    for x = 5, 42 do
      if inHead(x + 0.5, y + 0.5) then
        local shade = x >= 22 and not inHead(x + 1.5, y + 1.5)
        c:px(x, y, shade and K.skin_d or K.skin)
      end
    end
  end
  -- hair
  for y = 0, 36 do
    for x = 0, 47 do
      if inHair(x, y) then
        local edge = (not inHair(x, y + 1)) or (x >= 36 and not inHair(x + 1, y))
        c:px(x, y, edge and hairD or hair)
      end
    end
  end
  -- strands rising from the gaps between locks
  for _, s in ipairs({ { 15, 15, 17 }, { 21, 15, 18 }, { 27, 16, 18 }, { 33, 14, 17 } }) do c:vl(s[1], s[2], s[3], hairD) end
  -- angel-ring shine, broken into clusters
  c:hl(13, 17, 9, hairL); c:hl(11, 13, 10, hairL); c:hl(19, 21, 8, hairL); c:hl(27, 28, 8, hairL)
  -- hair shadow on the forehead (side away from the light)
  for x = 25, 38 do
    local y = fringeBottom(x) + 1
    if inHead(x + 0.5, y + 0.5) and not inHair(x, y) then c:px(x, y, K.skin_d) end
  end
  -- curly cowlick
  for _, p in ipairs({ { 25, 5 }, { 25, 4 }, { 26, 3 }, { 27, 2 }, { 28, 2 }, { 29, 3 }, { 29, 4 }, { 28, 4 } }) do c:px(p[1], p[2], hair) end
  selout(c)
  return c
end

local function arm(left, v)
  local c = canvas(48, 56)
  local sx, hx = left and 15 or 32, left and 11.5 or 36.5
  local sleeve = v.vest and K.shirt or K.shirt
  c:capsule(sx + 0.5, 40, hx + (left and 1 or -1), 44, 2.4, sleeve)
  c:capsule(sx + 0.5 + (left and 0 or 1), 41, hx + (left and 1 or 0), 44.5, 1.0, K.shirt_d)
  for y = 42, 50 do for x = math.floor(hx) - 4, math.floor(hx) + 4 do
    if inEll(x + 0.5, y + 0.5, hx, 46.5, 2.7, 2.7) then
      c:px(x, y, (x + 0.5 > hx + 0.5 and y + 0.5 > 47) and K.skin_d or K.skin)
    end
  end end
  selout(c)
  return c
end

-- ---------------------------------------------------------------- faces (28 x 12 at base cols 10..37, rows 21..32)
local EX = { 7, 19 }   -- eye left columns
local EY = 2           -- eye top row
local MX, MY = 14, 9   -- mouth: left of the two centre columns, top row

local function eyeOpen(c, ex, highlightRight)
  c:hl(ex + 1, ex + 2, EY, K.ink)
  c:hl(ex, ex + 3, EY + 1, K.ink); c:px(highlightRight and ex + 2 or ex + 1, EY + 1, K.white)
  c:hl(ex, ex + 3, EY + 2, K.ink)
  c:px(ex, EY + 3, K.ink); c:hl(ex + 1, ex + 2, EY + 3, K.iris); c:px(ex + 3, EY + 3, K.ink)
  c:hl(ex + 1, ex + 2, EY + 4, K.ink)
end
local function eyeHappy(c, ex) c:hl(ex + 1, ex + 2, EY + 2, K.ink); c:px(ex, EY + 3, K.ink); c:px(ex + 3, EY + 3, K.ink) end
local function eyeSleep(c, ex) c:px(ex, EY + 2, K.ink); c:px(ex + 3, EY + 2, K.ink); c:hl(ex + 1, ex + 2, EY + 3, K.ink) end
local function eyeLine(c, ex) c:hl(ex, ex + 3, EY + 3, K.ink) end
local function eyeDot(c, ex) c:rect(ex + 1, EY + 1, 2, 2, K.ink) end

local function blush(c)
  c:hl(2, 5, 8, K.blush); c:hl(3, 4, 9, K.blush_l)
  c:hl(22, 25, 8, K.blush); c:hl(23, 24, 9, K.blush_l)
end

local FACES = {
  calm = function(c) for _, x in ipairs(EX) do eyeOpen(c, x) end; c:px(MX - 1, MY, K.mouth); c:px(MX + 2, MY, K.mouth); c:hl(MX, MX + 1, MY + 1, K.mouth) end,
  shocked = function(c)
    for _, x in ipairs(EX) do eyeDot(c, x) end
    c:hl(MX, MX + 1, MY - 1, K.mouth_in); c:hl(MX - 1, MX + 2, MY, K.mouth_in); c:hl(MX - 1, MX + 2, MY + 1, K.mouth_in); c:hl(MX, MX + 1, MY + 2, K.mouth_in)
    c:vl(26, 0, 1, K.sweat); c:hl(25, 26, 2, K.sweat); c:hl(25, 26, 3, K.sweat)
  end,
  happy = function(c) for _, x in ipairs(EX) do eyeHappy(c, x) end; c:hl(MX - 1, MX + 2, MY, K.mouth_in); c:hl(MX, MX + 1, MY + 1, K.tongue) end,
  asleep = function(c) for _, x in ipairs(EX) do eyeSleep(c, x) end; c:px(MX + 1, MY + 1, K.mouth) end,
  chew = function(c) for _, x in ipairs(EX) do eyeLine(c, x) end; c:rect(MX, MY, 2, 2, K.mouth_in); c:px(25, 7, K.skin_d) end,
  alert = function(c) for _, x in ipairs(EX) do eyeOpen(c, x, true) end; c:hl(MX, MX + 1, MY + 1, K.mouth) end,
  content = function(c) for _, x in ipairs(EX) do eyeHappy(c, x) end; c:px(MX - 1, MY, K.mouth); c:px(MX + 2, MY, K.mouth); c:hl(MX, MX + 1, MY + 1, K.mouth) end,
  whistle = function(c) for _, x in ipairs(EX) do eyeLine(c, x) end; c:rect(MX + 2, MY, 2, 2, K.mouth_in) end,
}

local function face(name)
  local c = canvas(28, 12, 0)
  if name ~= "shocked" then blush(c) else c:hl(2, 5, 8, K.blush); c:hl(22, 25, 8, K.blush) end
  FACES[name](c)
  return c
end

-- ---------------------------------------------------------------- compose + sheet

local function composite(v, faceName)
  local img = Image(50, 58, ColorMode.RGB)
  img:clear(CLEAR)
  img:drawImage(base(v).img, Point(0, 0))
  img:drawImage(arm(true, v).img, Point(0, 0))
  img:drawImage(arm(false, v).img, Point(0, 0))
  img:drawImage(face(faceName).img, Point(1 + 10, 1 + 21))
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

local CROP = { x = 40, y = 62, w = 176, h = 112 }
local exprs = { "calm", "shocked", "happy", "asleep", "alert", "chew" }
local CELL = 54
local rowH = CROP.h + 8
local sheet = Image(CROP.w + 8 + CELL * 3 + 4, rowH * #VARIANTS + 4, ColorMode.RGB)
sheet:clear(C"e3ddee")
for i, v in ipairs(VARIANTS) do
  local y0 = 4 + (i - 1) * rowH
  local scene = Image(CROP.w, CROP.h, ColorMode.RGB)
  if room then scene:drawImage(room, Point(-CROP.x, -CROP.y)) else scene:clear(C"dcd4f2") end
  if bed then put(scene, bed, -4.5, -3.0, CROP.x, CROP.y) end
  if stand then put(scene, stand, 1.6, -3.4, CROP.x, CROP.y) end
  put(scene, composite(v, "calm"), -1.3, -2.3 - 2 / 16, CROP.x, CROP.y)   -- rig canvas centre at local (0, -2/16)
  sheet:drawImage(scene, Point(4, y0))
  for j, e in ipairs(exprs) do
    local img = composite(v, e)
    sheet:drawImage(img, Point(CROP.w + 8 + ((j - 1) % 3) * CELL, y0 + ((j - 1) // 3) * 58))
  end
end
lib.scaled(sheet, 4):saveAs(outPath)
print("saved " .. outPath)
