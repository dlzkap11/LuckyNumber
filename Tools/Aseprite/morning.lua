-- Morning (HOME) art: room backgrounds, furniture props and the jinx objects of the four morning rooms.
-- Everything is drawn procedurally so it can be re-generated and tweaked in code, then polished by hand.
--
-- Style (shared with protagonist.lua): 16 px = 1 Unity unit, chunky shapes, flat colours with one light
-- and one dark tone, a 1 px selective outline (dark tone of the colour it touches) on everything in front
-- of the walls, no gradients or dithering.
-- Props are drawn at the size of their placeholder box (+1 px outline each side); rooms are 320 x 174
-- (20 x 10.9 units); jinxes fit in 22 x 22 so JinxBlock shows them at their native pixel size.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir for .aseprite files> [--script-param preview=<dir for PNG previews>] --script morning.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P
local canvas, textWidth = lib.canvas, lib.textWidth
local PPU = 16

local art = {}      -- name -> canvas, in drawing order
local order = {}
local function add(name, c) art[name] = c; order[#order + 1] = name end

-- ---------------------------------------------------------------- props

-- Window with a morning sky in three flat bands. Used in the bedroom and the kitchen.
local function window(w, h, plant)
  local c = canvas(w, h)
  c:bevel(1, 0, w - 2, h - 3, P.w, P.w_l, P.w_d)
  local gx, gy, gw, gh = 4, 3, w - 8, h - 9
  local b1, b2 = gy + gh * 0.45, gy + gh * 0.75
  for y = gy, gy + gh - 1 do c:hl(gx, gx + gw - 1, y, y < b1 and P.sky or (y < b2 and P.sky_l or P.sun_l)) end
  c.clip = { gx, gy, gw, gh }
  local sx, sy = gx + math.floor(gw * 0.72), gy + math.floor(gh * 0.62)
  c:ell(sx, sy, 6.5, 6.5, P.sun_l)
  c:ell(sx, sy, 4.5, 4.5, P.sun)
  c:rect(sx - 2, sy - 2, 2, 2, P.w_l)
  local cx, cy = gx + math.floor(gw * 0.25), gy + math.floor(gh * 0.28)
  c:ell(cx, cy + 1, 5, 2, P.w_l); c:ell(cx + 1, cy - 1, 3, 2, P.w_l)
  for x = gx, gx + gw - 1 do
    local hgt = ({ 3, 2, 4 })[(x // 6) % 3 + 1]
    c:vl(x, gy + gh - hgt, gy + gh - 1, mix(P.sky_d, P.b_l, 0.4))
  end
  c:px(gx + 2, gy + 3, P.w_l); c:px(gx + 3, gy + 2, P.w_l); c:px(gx + 4, gy + 1, P.w_l)
  c.clip = nil
  c:rect(gx + gw // 2 - 1, gy, 2, gh, P.w)
  c:rect(gx, gy + gh // 2 - 1, gw, 2, P.w)
  c:hl(gx, gx + gw - 1, gy, P.sky_d)
  c:bevel(0, h - 4, w, 3, P.w, P.w_l, P.w_d)                          -- sill
  c:rect(1, h - 1, w - 2, 1, P.w_d)
  if plant then
    local px = w - 13
    c:rect(px, h - 9, 6, 5, P.r); c:rect(px - 1, h - 9, 8, 2, P.r_l)
    c:ell(px + 1, h - 11, 2, 2.5, P.green); c:ell(px + 4, h - 12, 2.5, 3, mix(P.green, C"2e6b3a", 0.3))
  end
  c:selout()
  return c
end

-- Bed with the headboard on the left, where the protagonist's head lies. Mattress top at row 21.
local function bed()
  local c = canvas(84, 38)
  c:rect(2, 32, 4, 6, P.wood_d); c:rect(76, 32, 4, 6, P.wood_d)
  c:bevel(0, 3, 9, 31, P.wood, P.wood_l, P.wood_d); c:round(0, 3, 9, 31)
  c:inset(2, 7, 5, 14, P.wood_l, P.wood_hl, P.wood_d)
  c:bevel(4, 27, 76, 6, P.wood, P.wood_l, P.wood_d)
  c:bevel(8, 21, 70, 7, P.w, P.w_l, P.w_d)
  c:ell(19, 19.5, 8.5, 3.5, P.w_d); c:ell(19, 19, 8.5, 3.2, P.w_l); c:hl(14, 22, 18, P.w)
  c:bevel(28, 18, 48, 13, P.b, P.b_l, P.b_d)
  c:rect(28, 18, 48, 3, P.w_l); c:hl(28, 75, 21, P.b_d)
  for y = 24, 28, 4 do for x = 31 + ((y // 4) % 2) * 3, 72, 6 do c:rect(x, y, 2, 1, P.b_l) end end
  c:bevel(74, 13, 10, 21, P.wood, P.wood_l, P.wood_d); c:round(74, 13, 10, 21)
  c:inset(76, 16, 6, 8, P.wood_l, P.wood_hl, P.wood_d)
  c:selout()
  return c
end

local function nightstand()
  local c = canvas(28, 26)
  c:rect(2, 21, 3, 5, P.wood_d); c:rect(23, 21, 3, 5, P.wood_d)
  c:bevel(1, 3, 26, 19, P.wood, P.wood_l, P.wood_d)
  c:bevel(0, 0, 28, 3, P.wood_l, P.wood_hl, P.wood)
  for _, y in ipairs({ 5, 13 }) do
    c:inset(3, y, 22, 7, P.wood_l, P.wood_hl, P.wood_d)
    c:rect(13, y + 3, 2, 1, P.g)
  end
  c:selout()
  return c
end

local function bathMirror()
  local c = canvas(42, 48)
  c:bevel(0, 0, 42, 48, P.m, P.m_l, P.m_d); c:round(0, 0, 42, 48)
  c:rect(2, 2, 38, 44, P.m_d)
  c:rect(3, 3, 36, 42, P.sky_l); c:rect(3, 30, 36, 15, mix(P.sky_l, P.sky, 0.5))
  for i = 0, 9 do c:rect(7 + i, 20 - i, 2, 1, P.w_l) end
  for i = 0, 5 do c:px(13 + i, 23 - i, P.w_l) end
  c:selout()
  return c
end

local function sink()
  local c = canvas(48, 29)
  c:bevel(15, 25, 18, 4, P.w, P.w_l, P.w_d)
  c:bevel(18, 12, 12, 14, P.w, P.w_l, P.w_d)
  c:ell(24, 8, 23, 6, P.w_d, function(_, y) return y >= 8 end)
  c:ell(23, 8, 22, 5, P.w, function(_, y) return y >= 8 end)
  c:bevel(0, 6, 48, 3, P.w_l, P.w_l, P.w_d)
  c:bevel(20, 0, 8, 2, P.m, P.m_l, P.m_d); c:rect(26, 2, 2, 2, P.m_d); c:rect(22, 2, 3, 4, P.m)
  c:rect(17, 3, 2, 2, P.r_l); c:rect(30, 3, 2, 2, P.sky_d)
  c:bevel(37, 1, 5, 5, P.p, P.p_l, P.p_d)
  c:vl(39, -3, 0, P.b); c:px(39, -3, P.w_l)
  c:selout()
  return c
end

local function toilet()
  local c = canvas(26, 35)
  c:bevel(3, 0, 20, 12, P.w, P.w_l, P.w_d); c:round(3, 0, 20, 12)
  c:rect(10, 2, 5, 1, P.m)
  c:shape(function(x, y)
    if y < 14 or y > 28 then return false end
    return math.abs(x - 13) <= 11 - (y - 14) * 0.4
  end, P.w)
  c:shape(function(x, y)
    if y < 14 or y > 28 then return false end
    local half = 11 - (y - 14) * 0.4
    return x - 13 > half - 2.5
  end, P.w_d)
  c:ell(13, 14, 11.5, 3.6, P.w_d); c:ell(13, 13.5, 11, 3.2, P.w_l)
  c:bevel(6, 28, 14, 7, P.w, P.w_l, P.w_d)
  c:selout()
  return c
end

local function towel()
  local c = canvas(16, 26)
  c:bevel(2, 2, 12, 24, P.p, P.p_l, P.p_d)
  c:rect(2, 2, 12, 5, P.p_l); c:hl(2, 13, 7, P.p_d)
  c:hl(3, 12, 18, P.w_l); c:hl(3, 12, 20, P.w_l)
  c:bevel(0, 1, 16, 2, P.m, P.m_l, P.m_d)
  c:rect(0, 0, 1, 4, P.m_d); c:rect(15, 0, 1, 4, P.m_d)
  c:selout()
  return c
end

local function fridge()
  local c = canvas(34, 82)
  c:rect(3, 79, 4, 3, P.scr); c:rect(27, 79, 4, 3, P.scr)
  c:bevel(0, 0, 34, 80, P.w, P.w_l, P.w_d); c:round(0, 0, 34, 80)
  c:hl(1, 32, 26, P.w_d)
  c:bevel(3, 14, 2, 9, P.m, P.m_l, P.m_d)
  c:bevel(3, 30, 2, 22, P.m, P.m_l, P.m_d)
  c:rect(6, 73, 22, 2, P.w_d)
  c:bevel(16, 38, 10, 12, P.note, P.w_l, mix(P.note, P.g, 0.4))
  for y = 41, 47, 2 do c:hl(18, 24, y, mix(P.note, P.b, 0.35)) end
  c:rect(20, 37, 2, 2, P.r)
  c:rect(10, 9, 3, 3, P.yellow); c:rect(23, 15, 3, 3, P.green); c:rect(27, 33, 3, 3, P.b)
  c:selout()
  return c
end

local function kitchenTable()
  local c = canvas(122, 22)
  c:bevel(6, 6, 5, 16, P.wood, P.wood_l, P.wood_d)
  c:bevel(111, 6, 5, 16, P.wood, P.wood_l, P.wood_d)
  c:bevel(3, 3, 116, 4, P.wood, P.wood_l, P.wood_d)
  c:bevel(0, 0, 122, 3, P.wood_l, P.wood_hl, P.wood)
  for y = 0, 6 do
    for x = 14, 107 do
      if y < 5 or (x % 4 < 3) then
        local a, b = (x // 2) % 2 == 0, (y // 2) % 2 == 0
        c:px(x, y, (a and b) and P.r or ((a or b) and P.r_l or P.w_l))
      end
    end
  end
  c:selout()
  return c
end

-- Front door; the brass knob sits 1 unit (16 px) left of the centre.
local function door()
  local c = canvas(44, 90)
  c:bevel(0, 0, 44, 90, P.wood_d, P.wood, C"4a2f1d")
  c:bevel(3, 3, 38, 87, P.wood, P.wood_l, P.wood_d)
  for _, r in ipairs({ { 7, 8, 13, 30 }, { 24, 8, 13, 30 }, { 7, 46, 13, 38 }, { 24, 46, 13, 38 } }) do
    c:inset(r[1], r[2], r[3], r[4], P.wood, P.wood_l, P.wood_d)
    c:rect(r[1] + 2, r[2] + 2, r[3] - 4, r[4] - 4, P.wood_l)
  end
  c:rect(21, 40, 2, 2, P.g_d)
  c:bevel(4, 41, 4, 9, P.g_d, P.g, P.g_d)
  c:rect(5, 43, 3, 3, P.g); c:px(5, 43, P.g_l)
  c:px(6, 47, P.scr)
  c:selout()
  return c
end

local function shoes()
  local c = canvas(38, 10)
  local function shoe(x0)
    c:rect(x0, 8, 17, 2, P.brown_d)
    c:rect(x0, 3, 9, 5, P.brown); c:ell(x0 + 11, 7, 6, 3, P.brown, function(_, y) return y < 8 end)
    c:hl(x0 + 2, x0 + 6, 3, P.brown_d)
    c:hl(x0 + 1, x0 + 8, 4, P.brown_l)
    c:px(x0 + 9, 5, P.w_d); c:px(x0 + 11, 5, P.w_d)
  end
  shoe(1); shoe(20)
  c:selout()
  return c
end

local function umbrellaStand()
  -- Two folded umbrellas standing IN the stand: drawn over the dark opening and the back of the rim,
  -- then cut off by the front lip of the rim so they read as going down inside it.
  local c = canvas(16, 26)
  local top = 8                                                            -- rim centre row
  c:bevel(2, top, 12, 26 - top, P.ceramic, P.ceramic_l, P.ceramic_d)
  c:ell(8, top, 6.5, 1.8, P.ceramic_l); c:ell(8, top, 4.5, 1, P.scr_d)     -- rim and dark opening
  -- red umbrella: closed canopy tapering to a point, black tip on top
  for y = 1, top + 1 do
    local x0, x1 = 10, 10                                                   -- tip
    if y >= 6 then x0, x1 = 9, 11 elseif y >= 3 then x0, x1 = 10, 11 end   -- widening folds
    c:hl(x0, x1, y, P.r); c:px(x1, y, P.r_d)
  end
  c:px(10, 0, P.scr)
  -- wooden crook handle of a second umbrella
  c:vl(6, 1, top + 1, P.wood); c:px(5, 0, P.wood); c:px(4, 0, P.wood); c:px(3, 1, P.wood); c:px(3, 2, P.wood_d)
  -- front lip of the rim over both shafts
  c:shape(function(x, y)
    local dx, dy = (x - 8) / 6.5, (y - top) / 1.8
    local ix, iy = (x - 8) / 4.5, (y - top) / 1.0
    return y > top and dx * dx + dy * dy <= 1 and ix * ix + iy * iy > 1
  end, P.ceramic_l)
  c:hl(3, 12, 14, P.ceramic_l); c:hl(3, 12, 21, P.ceramic_l)
  c:selout()
  return c
end

-- ---------------------------------------------------------------- jinxes (22 x 22)
-- Phone lying on its side (landscape) so the alarm time fits the screen.
-- `lucky` shows the time in green with a sparkle; otherwise it is red (see P.jinx / P.luck).
local function phone(time, lucky)
  local c = canvas(22, 22)
  c:bevel(0, 5, 22, 13, P.scr, P.scr_l, P.scr_d); c:round(0, 5, 22, 13)
  c:rect(2, 7, 18, 9, P.scr_d); c:rect(2, 13, 18, 3, C"5b6cc0")
  c:px(1, 11, P.scr_d)
  c:text(2 + (18 - textWidth(time)) // 2 + 1, 8, time, lucky and P.luck or P.jinx)
  c:hl(8, 14, 15, P.w_l)
  if lucky then c:sparkle(19, 2) end
  c:selout()
  return c
end

local function wallClock(time, lucky)
  local c = canvas(22, 22)
  c:line(11, 0, 5, 4, P.m_d); c:line(11, 0, 16, 4, P.m_d); c:rect(10, 0, 2, 1, P.g)
  c:bevel(0, 4, 22, 15, P.w, P.w_l, P.w_d); c:round(0, 4, 22, 15)
  c:rect(2, 6, 18, 10, P.scr_d)
  c:text(2 + (18 - textWidth(time)) // 2 + 1, 8, time, lucky and P.luck or P.jinx)
  if lucky then c:sparkle(19, 2) end
  c:selout()
  return c
end

local function calendar()
  local c = canvas(22, 22)
  c:bevel(1, 2, 20, 20, P.w_l, P.w_l, P.w_d)
  c:bevel(1, 2, 20, 7, P.r, P.r_l, P.r_d)
  c:text(1 + (20 - textWidth("FRI")) // 2, 3, "FRI", P.w_l)
  c:text(1 + (20 - textWidth("13", 2, 2)) // 2, 10, "13", P.r_d, 2, 2)
  for _, x in ipairs({ 5, 10, 15 }) do c:rect(x, 0, 2, 3, P.m) end
  c:px(20, 21, CLEAR); c:px(19, 21, P.w_d); c:px(20, 20, P.w_d)
  c:selout()
  return c
end

local function hangingMirror()
  local c = canvas(22, 22)
  c:line(11, 0, 6, 3, P.m_d); c:line(11, 0, 15, 3, P.m_d)
  c:bevel(4, 3, 14, 19, P.g, P.g_l, P.g_d); c:round(4, 3, 14, 19)
  c:rect(6, 5, 10, 15, P.sky_l); c:rect(6, 14, 10, 6, P.sky)
  for i = 0, 4 do c:px(8 + i, 11 - i, P.w_l) end
  c:px(9 + 3, 14 - 1, P.w_l); c:px(11 + 3, 14 - 3, P.w_l)
  c:selout()
  return c
end

local function spilledSalt()
  local c = canvas(22, 22)
  local ux, uy = 0.9, 0.44
  local vx, vy = -uy, ux
  local cx, cy = 8, 11
  local function L(x, y) local dx, dy = x - cx, y - cy; return dx * ux + dy * uy, dx * vx + dy * vy end
  c:shape(function(x, y) local u, v = L(x, y); return u >= -6 and u <= 3.5 and math.abs(v) <= 4 end, P.w)
  c:shape(function(x, y) local u, v = L(x, y); return u >= -6 and u <= 3.5 and v >= 2.5 and v <= 4 end, P.w_d)
  c:shape(function(x, y) local u, v = L(x, y); return u >= -3.5 and u <= 0 and math.abs(v) <= 4 end, P.b_l)
  c:shape(function(x, y) local u, v = L(x, y); return u > 3.5 and u <= 6.5 and math.abs(v) <= 3.2 end, P.m)
  c:shape(function(x, y) local u, v = L(x, y); return math.abs(u - 5) < 0.6 and math.abs(v) < 0.7 end, P.scr)
  c:ell(17.5, 18.5, 4, 2, P.w_l)
  c:selout()
  for _, p in ipairs({ { 13, 20 }, { 15, 21 }, { 21, 16 }, { 12, 18 } }) do c:px(p[1], p[2], P.w_l) end
  return c
end

local function crossedKnives()
  local c = canvas(22, 22)
  local function knife(ax, ay, bx, by, handle)
    local mx, my = ax + (bx - ax) * 0.4, ay + (by - ay) * 0.4
    c:capsule(ax, ay, bx, by, 2.2, P.out)
    c:capsule(mx, my, bx, by, 1.3, P.m_l)
    c:capsule(ax, ay, mx, my, 1.4, handle)
  end
  knife(19, 3, 3, 19, P.wood)
  knife(3, 3, 19, 19, P.scr_l)
  c:selout()
  return c
end

local function coffeeMug()
  local c = canvas(22, 22)
  c:ell(16.5, 13.5, 3.5, 4, P.w, function(x, y) local dx, dy = (x - 16.5) / 1.6, (y - 13.5) / 2.2; return x > 14 and dx * dx + dy * dy > 1 end)
  c:bevel(2, 8, 13, 13, P.w, P.w_l, P.w_d)
  c:rect(2, 14, 13, 2, P.r)
  c:ell(8.5, 8, 6.5, 2.5, P.w_l)
  c:ell(8.5, 8.3, 5, 1.6, P.coffee)
  c:rect(5, 8, 2, 1, P.foam_l); c:rect(9, 7, 2, 1, P.foam_l); c:px(12, 8, P.foam)
  c:selout()
  local steam = C("ffffff", 180)
  for _, s in ipairs({ { 6, 0 }, { 10, 1 } }) do for i = 0, 4 do c:px(s[1] + ((i // 2) % 2), s[2] + i, steam) end end
  return c
end

local function openingUmbrella()
  local c = canvas(22, 22)
  local ribs = { 1, 6, 11, 16, 21 }
  c:shape(function(x, y)
    local dx, dy = (x - 11) / 10.5, (y - 12) / 9
    if dx * dx + dy * dy > 1 or y > 12 then return false end
    for i = 1, #ribs - 1 do
      local a, b = ribs[i], ribs[i + 1]
      if x >= a and x <= b then return y <= 12 - math.sin((x - a) / (b - a) * math.pi) * 2 end
    end
    return true
  end, P.r)
  c:shape(function(x, y) return x < 7 and y < 10 and pc.rgbaA(c:get(x, y)) > 0 end, P.r_l)
  c:shape(function(x, y) return x > 16 and pc.rgbaA(c:get(x, y)) > 0 end, P.r_d)
  for _, rx in ipairs(ribs) do c:line(11, 3, rx, 11, P.r_d) end
  c:vl(11, 1, 2, P.m)
  c:vl(11, 12, 18, P.m_d)
  c:px(11, 19, P.wood); c:px(10, 20, P.wood); c:px(9, 20, P.wood); c:px(8, 19, P.wood)
  c:selout()
  return c
end

local function horseshoe(pointsUp)
  local c = canvas(22, 22)
  local cx, cy = 11, 12.5
  local function inShoe(x, y)
    if pointsUp == false then y = 22 - y end
    local dx, dy = x - cx, y - cy
    local d = math.sqrt(dx * dx + dy * dy)
    if y >= cy then return d <= 9 and d >= 4.5 end
    return y >= 2 and ((x >= 2 and x <= 6.5) or (x >= 15.5 and x <= 20))
  end
  c:shape(inShoe, P.iron)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x - 1, y) or not inShoe(x, y - 1)) end, P.iron_l)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x + 1, y) or not inShoe(x, y + 1)) end, P.iron_d)
  for _, y0 in ipairs({ 6, 11 }) do
    local y = pointsUp == false and 21 - y0 or y0
    c:px(4, y, P.iron_d); c:px(17, y, P.iron_d)
  end
  if pointsUp then
    c:sparkle(11, 7); c:px(8, 3, P.sun_l)                                   -- luck held in the cup
  else
    for _, r in ipairs({ { 3, 15 }, { 4, 16 }, { 5, 18 }, { 18, 13 }, { 17, 18 }, { 16, 14 } }) do
      if c:opaque(r[1], r[2]) then c:px(r[1], r[2], C"9a5a3a") end           -- rust: its luck ran out
    end
  end
  c:selout()
  return c
end

-- Seen from above, heading right: it peeks out from behind the bedroom window frame.
local function ladybug()
  local c = canvas(22, 22)
  local red, redL, black = C"e0453a", C"f58a70", C"2a2230"
  for _, x in ipairs({ 7, 11, 15 }) do c:line(x, 4, x - 1, 1, black); c:line(x, 18, x - 1, 21, black) end -- legs
  c:line(19, 9, 21, 6, black); c:line(19, 13, 21, 16, black)                -- antennae
  c:ell(17, 11, 3.5, 3.5, black)                                            -- head
  c:px(19, 9, P.w_l); c:px(19, 13, P.w_l)                                   -- eyes
  c:ell(10, 11, 8, 7, red)                                                  -- shell
  c:ell(8, 8, 4.5, 2.5, redL, function(x, y) return y < 8.5 end)           -- shine
  c:hl(2, 17, 11, black)                                                    -- where the wings part
  for _, s in ipairs({ { 6, 8 }, { 12, 7 }, { 6, 14 }, { 12, 15 } }) do c:ell(s[1], s[2], 1.6, 1.6, black) end
  c:selout()
  return c
end

-- ---------------------------------------------------------------- rooms (320 x 174, no outline)
local RW, RH, FLOOR_Y, BASE_Y = 320, 174, 151, 147

local function plankFloor(c, base, light, dark, seed)
  for y = FLOOR_Y, RH - 1 do c:hl(0, RW - 1, y, base) end
  c:hl(0, RW - 1, FLOOR_Y, light)
  for row = 0, 5 do
    local y0 = FLOOR_Y + 1 + row * 4
    c:hl(0, RW - 1, y0 + 3, dark)
    for x = (row * 23 + seed) % 40, RW - 1, 40 do c:vl(x, y0, y0 + 2, dark) end
  end
end

local function baseboard(c, col, light, dark)
  c:rect(0, BASE_Y, RW, FLOOR_Y - BASE_Y, col)
  c:hl(0, RW - 1, BASE_Y, light); c:hl(0, RW - 1, FLOOR_Y - 1, dark)
end

local function crown(c, col, dark) c:rect(0, 0, RW, 3, col); c:hl(0, RW - 1, 3, dark) end

-- Opening on the right edge into the next room (matches the old Doorway placeholder: x 8.4..10, y -4..1.6).
local function doorway(c, wall, trim, trimDark)
  local x0, y0 = 294, 61
  c:rect(x0, y0, RW - x0, FLOOR_Y - y0, mix(wall, P.out, 0.5))
  c:rect(x0, FLOOR_Y - 20, RW - x0, 20, mix(wall, P.out, 0.4))
  c:rect(x0 - 3, y0 - 3, 3, FLOOR_Y - y0 + 3, trim); c:vl(x0 - 1, y0, FLOOR_Y - 1, trimDark)
  c:rect(x0 - 3, y0 - 3, RW - x0 + 3, 3, trim); c:hl(x0, RW - 1, y0 - 1, trimDark)
end

local function bedroom()
  local c = canvas(RW, RH, 0)
  local wall, motif = C"dcd4f2", C"c8bdea"
  c:rect(0, 0, RW, BASE_Y, wall)
  for gy = 0, BASE_Y, 16 do
    for gx = ((gy // 16) % 2) * 8, RW, 16 do
      local x, y = gx + 4, gy + 8
      c:px(x, y - 1, motif); c:px(x - 1, y, motif); c:px(x + 1, y, motif); c:px(x, y + 1, motif)
    end
  end
  crown(c, C"efeaf9", C"bfb5df")
  baseboard(c, P.w, P.w_l, P.w_d)
  plankFloor(c, C"b07d55", C"c99670", C"86593a", 7)
  doorway(c, wall, P.w, P.w_d)
  return c
end

local function bathroom()
  local c = canvas(RW, RH, 0)
  local paint = C"cdeaf3"
  c:rect(0, 0, RW, BASE_Y, paint)
  crown(c, C"e6f6fa", C"a9d0dc")
  local top = 79
  c:rect(0, top - 3, RW, 3, C"6fb3c6")
  for y = top, BASE_Y - 1 do
    for x = 0, RW - 1 do
      local ty, tx = (y - top) % 8, x % 10
      c:px(x, y, (ty == 7 or tx == 9) and C"b5d5de" or C"eaf7fa")
    end
  end
  baseboard(c, C"9fc7d3", C"c4e0e8", C"7aa9b8")
  for y = FLOOR_Y, RH - 1 do
    for x = 0, RW - 1 do
      c:px(x, y, (((x // 10) + ((y - FLOOR_Y) // 6)) % 2 == 0) and C"e6f2f5" or C"a9cfda")
    end
  end
  doorway(c, paint, P.w, P.w_d)
  return c
end

local function kitchen()
  local c = canvas(RW, RH, 0)
  local wall, stripe = C"fae6c0", C"f2d6a6"
  c:rect(0, 0, RW, BASE_Y, wall)
  for x = 0, RW - 1, 10 do c:rect(x, 0, 3, BASE_Y, stripe) end
  crown(c, C"fff3dc", C"dcc08e")
  -- wall shelf with jars
  c:rect(100, 48, 46, 3, P.wood_l); c:hl(100, 145, 50, P.wood_d)
  c:rect(104, 51, 2, 4, P.wood_d); c:rect(140, 51, 2, 4, P.wood_d)
  for i, col in ipairs({ P.r_l, P.yellow, P.green }) do
    local x = 104 + (i - 1) * 13
    c:rect(x, 40, 8, 8, mix(col, P.w_l, 0.3)); c:rect(x, 38, 8, 2, P.wood); c:vl(x + 7, 40, 47, mix(col, P.out, 0.25))
  end
  baseboard(c, C"e3c79a", C"f3dfbc", C"b99a6b")
  for y = FLOOR_Y, RH - 1 do
    for x = 0, RW - 1 do
      local row = (y - FLOOR_Y) // 6
      local tx = (x + row * 7) % 14
      if (y - FLOOR_Y) % 6 == 5 or tx == 13 then c:px(x, y, C"8f5236")
      else c:px(x, y, (((x + row * 7) // 14) % 3 == 0) and C"b86f48" or C"c97f55") end
    end
  end
  doorway(c, wall, C"e3c79a", C"b99a6b")
  return c
end

local function entryway()
  local c = canvas(RW, RH, 0)
  local wall = C"e8dac6"
  c:rect(0, 0, RW, BASE_Y, wall)
  crown(c, C"f4ecdf", C"c9b597")
  local top = 100
  c:rect(0, top, RW, BASE_Y - top, C"cfb48f")
  c:rect(0, top - 3, RW, 3, C"a88660"); c:hl(0, RW - 1, top - 1, C"7f6142")
  for x = 5, RW - 26, 26 do
    c:rect(x, top + 5, 21, BASE_Y - top - 10, C"c4a882")
    c:hl(x, x + 20, top + 5, C"a88660"); c:vl(x, top + 5, BASE_Y - 6, C"a88660")
  end
  c:rect(21, 44, 44, 3, P.wood); c:hl(21, 64, 46, P.wood_d)
  for _, x in ipairs({ 27, 42, 57 }) do c:rect(x, 47, 2, 3, P.g) end
  baseboard(c, C"8a6a4a", C"a8866a", C"624a33")
  plankFloor(c, C"7f573c", C"9a6c4c", C"5b3d29", 19)
  -- door mat on the floor right in front of the door (door spans px 227..272, its foot at FLOOR_Y)
  c:rect(230, FLOOR_Y, 40, 4, C"a3392f"); c:hl(230, 269, FLOOR_Y, C"c85a4b"); c:hl(230, 269, FLOOR_Y + 3, C"6e2620")
  return c
end

-- ---------------------------------------------------------------- build
add("Room_Bedroom", bedroom())
add("Room_Bathroom", bathroom())
add("Room_Kitchen", kitchen())
add("Room_Entryway", entryway())

add("Prop_Bedroom_Window", window(50, 38, false))
add("Prop_Bed", bed())
add("Prop_Nightstand", nightstand())
add("Prop_Bath_Mirror", bathMirror())
add("Prop_Sink", sink())
add("Prop_Toilet", toilet())
add("Prop_Towel", towel())
add("Prop_Fridge", fridge())
add("Prop_Kitchen_Window", window(50, 35, true))
add("Prop_Kitchen_Table", kitchenTable())
add("Prop_Front_Door", door())
add("Prop_Shoes", shoes())
add("Prop_Umbrella_Stand", umbrellaStand())

add("Jinx_Phone_644", phone("6:44"))
add("Jinx_Phone_707", phone("7:07", true))
add("Jinx_Calendar_Fri13", calendar())
add("Jinx_Mirror", hangingMirror())
add("Jinx_Clock_744", wallClock("7:44"))
add("Jinx_Clock_711", wallClock("7:11", true))
add("Jinx_Salt", spilledSalt())
add("Jinx_Knives", crossedKnives())
add("Jinx_Coffee", coffeeMug())
add("Jinx_Umbrella", openingUmbrella())
add("Jinx_Horseshoe_Down", horseshoe(false))
add("Jinx_Horseshoe_Up", horseshoe(true))
add("Jinx_Ladybug", ladybug())

for _, name in ipairs(order) do lib.save(art[name], outDir, name) end
print("saved " .. #order .. " sprites to " .. outDir)

-- ---------------------------------------------------------------- previews
if not previewDir then return end

-- Each room composed the way RoomBuilder lays it out (props centred on their position).
local layouts = {
  { "Room_Bedroom", {
    { "Prop_Bedroom_Window", -4.5, 2.0 }, { "Prop_Bed", -4.5, -3.0 }, { "Prop_Nightstand", 1.6, -3.4 },
    { "Jinx_Phone_644", 1.6, -1.75 }, { "Jinx_Calendar_Fri13", 5.8, 1.2 }, { "Jinx_Ladybug", -2.1, 2.3 } } },
  { "Room_Bathroom", {
    { "Prop_Bath_Mirror", 4.0, 0.2 }, { "Prop_Sink", 4.0, -3.3 }, { "Prop_Toilet", -6.5, -3.1 }, { "Prop_Towel", -2.6, 0.4 },
    { "Jinx_Clock_744", -4.6, 2.2 } } },
  { "Room_Kitchen", {
    { "Prop_Fridge", -7.6, -1.6 }, { "Prop_Kitchen_Window", 3.0, 2.2 }, { "Prop_Kitchen_Table", 3.0, -3.5 },
    { "Jinx_Salt", 2.4, -1.9 }, { "Jinx_Coffee", 4.5, -1.9 }, { "Jinx_Knives", 6.6, -1.9 } } },
  { "Room_Entryway", {
    { "Prop_Front_Door", 5.6, -1.15 }, { "Prop_Shoes", -1.2, -3.9 }, { "Prop_Umbrella_Stand", -5.0, -3.4 },
    { "Jinx_Umbrella", -5.0, -1.3 }, { "Jinx_Horseshoe_Up", 5.6, 2.8 } } },
}

for _, l in ipairs(layouts) do
  local room = Image(art[l[1]].img)
  for _, p in ipairs(l[2]) do
    local a = art[p[1]].img
    room:drawImage(a, Point(math.floor(RW / 2 + p[2] * PPU - a.width / 2 + 0.5), math.floor(RH / 2 - p[3] * PPU - a.height / 2 + 0.5)))
  end
  lib.scaled(room, 3):saveAs(previewDir .. "/" .. l[1] .. "_mock.png")
end

local items = {}
for _, name in ipairs(order) do if not name:find("^Room_") then items[#items + 1] = name end end
local SW, pad = 360, 4
local x, y, rowH, placed = pad, pad, 0, {}
for _, name in ipairs(items) do
  local img = art[name].img
  if x + img.width + pad > SW then x = pad; y = y + rowH + pad; rowH = 0 end
  placed[#placed + 1] = { img, x, y }
  x = x + img.width + pad
  rowH = math.max(rowH, img.height)
end
local sheet = Image(SW, y + rowH + pad, ColorMode.RGB)
sheet:clear(C"8f8a99")
for _, p in ipairs(placed) do sheet:drawImage(p[1], Point(p[2], p[3])) end
lib.scaled(sheet, 4):saveAs(previewDir .. "/sheet.png")
print("previews in " .. previewDir)
