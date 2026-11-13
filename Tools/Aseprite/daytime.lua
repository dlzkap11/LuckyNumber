-- Daytime (OFFICE) art: elevator lobby -> my desk -> break room -> meeting room, their props and jinxes.
-- Same house style as morning.lua / commute.lua: 16 px per unit, flat colours with one light and one dark
-- tone, selective outline on everything in front of the walls. Rooms are 320 x 174 with the doorway to the
-- next room drawn in (except the last room, which has an exit door prop); jinxes fit in 22 x 22.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir for .aseprite files> [--script-param preview=<dir for PNG previews>] --script daytime.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P
local canvas, textWidth = lib.canvas, lib.textWidth
local PPU = 16

local O = {
  steel = C"aab2c2", steel_d = C"858ea2", steel_l = C"d2d8e4",
  glass = C"a9d8ee", glass_d = C"86bcd8", glass_l = C"d8f0fa",
  screen = C"3c5a8c", screen_l = C"6f93c8",
  led = C"ff6a5a", led_bg = C"262330", lit = C"ffd36a",
  vend = C"d9534f", vend_d = C"a83c3a", vend_l = C"f07d76",
  sofa = C"6f86b0", sofa_d = C"546a92", sofa_l = C"91a6cc",
  plant = C"4f9a5e", plant_d = C"3a7848", plant_l = C"74c084",
  pot = C"c9b8a2", pot_d = C"a8967e",
  green = C"4cae6a", exit = C"3fb27a",
}

local art, order = {}, {}
local function add(name, c) art[name] = c; order[#order + 1] = name end

-- ---------------------------------------------------------------- rooms (320 x 174, no outline)
local RW, RH, FLOOR_Y, BASE_Y = 320, 174, 151, 147

local function baseboard(c, col, light, dark)
  c:rect(0, BASE_Y, RW, FLOOR_Y - BASE_Y, col)
  c:hl(0, RW - 1, BASE_Y, light); c:hl(0, RW - 1, FLOOR_Y - 1, dark)
end
local function crown(c, col, dark) c:rect(0, 0, RW, 3, col); c:hl(0, RW - 1, 3, dark) end
local function doorway(c, wall, trim, trimDark)
  local x0, y0 = 294, 61
  c:rect(x0, y0, RW - x0, FLOOR_Y - y0, mix(wall, P.out, 0.5))
  c:rect(x0, FLOOR_Y - 20, RW - x0, 20, mix(wall, P.out, 0.4))
  c:rect(x0 - 3, y0 - 3, 3, FLOOR_Y - y0 + 3, trim); c:vl(x0 - 1, y0, FLOOR_Y - 1, trimDark)
  c:rect(x0 - 3, y0 - 3, RW - x0 + 3, 3, trim); c:hl(x0, RW - 1, y0 - 1, trimDark)
end
local function carpet(c, base, fleck)
  for y = FLOOR_Y, RH - 1 do c:hl(0, RW - 1, y, base) end
  c:hl(0, RW - 1, FLOOR_Y, mix(base, P.w_l, 0.3))
  for y = FLOOR_Y + 3, RH - 1, 4 do for x = (y * 7) % 11, RW - 1, 11 do c:px(x, y, fleck) end end
end
-- a ceiling light strip
local function lights(c, col)
  for x = 30, RW - 40, 90 do c:rect(x, 3, 40, 3, col); c:hl(x, x + 39, 6, mix(col, P.out, 0.2)) end
end

local function lobby()
  local c = canvas(RW, RH, 0)
  local wall = C"d6d9e2"
  c:rect(0, 0, RW, BASE_Y, wall)
  -- tall stone panels
  for x = 0, RW - 1, 40 do c:vl(x, 4, BASE_Y - 1, C"c3c7d3"); c:vl(x + 1, 4, BASE_Y - 1, C"e6e8ef") end
  crown(c, C"eceef3", C"b6bac8"); lights(c, C"fff6dc")
  -- company logo on the wall: a four-leaf mark
  for _, d in ipairs({ { -3, -3 }, { 3, -3 }, { -3, 3 }, { 3, 3 } }) do c:ell(60 + d[1], 40 + d[2], 3.2, 3.2, O.green) end
  c:rect(59, 46, 2, 6, O.green)
  baseboard(c, C"9aa0b2", C"b8bdcc", C"7a8094")
  for y = FLOOR_Y, RH - 1 do
    for x = 0, RW - 1 do c:px(x, y, (((x // 20) + ((y - FLOOR_Y) // 8)) % 2 == 0) and C"e8e6e0" or C"d6d2c8") end
  end
  c:hl(0, RW - 1, FLOOR_Y, P.w_l)
  for x = 8, RW - 1, 40 do c:hl(x, x + 10, FLOOR_Y + 2, P.w_l) end      -- polish glints
  doorway(c, wall, C"b6bac8", C"8a8fa0")
  return c
end

local function officeFloor()
  local c = canvas(RW, RH, 0)
  local wall = C"dde3d6"
  c:rect(0, 0, RW, BASE_Y, wall)
  c:rect(0, 100, RW, BASE_Y - 100, C"cfd7c6")                             -- lower wall tone
  c:hl(0, RW - 1, 100, C"bfc8b5")
  crown(c, C"edf0e8", C"b9c2ae"); lights(c, C"fff6dc")
  -- a cork board with sticky notes
  c:rect(130, 40, 46, 30, C"c99a6a"); c:rect(132, 42, 42, 26, C"dcae7c")
  for i, col in ipairs({ P.yellow, P.p_l, P.sky, P.yellow }) do c:rect(135 + (i - 1) * 10, 46 + (i % 2) * 8, 7, 7, col) end
  baseboard(c, C"8f9a86", C"aab49f", C"6f7966")
  carpet(c, C"8c98ad", C"7a869c")
  doorway(c, wall, C"b9c2ae", C"8f9a86")
  return c
end

local function breakRoom()
  local c = canvas(RW, RH, 0)
  local wall = C"f6e3d0"
  c:rect(0, 0, RW, BASE_Y, wall)
  for x = 0, RW - 1, 12 do c:rect(x, 0, 2, BASE_Y, C"efd7c0") end
  crown(c, C"fff1e4", C"dcc0a4"); lights(c, C"fff6dc")
  -- round wall clock and a small framed poster
  c:ell(150, 40, 10, 10, P.w_l); c:ell(150, 40, 8, 8, P.w)
  c:vl(150, 34, 40, P.scr); c:hl(150, 154, 40, P.scr)
  c:rect(196, 30, 30, 22, P.wood); c:rect(198, 32, 26, 18, P.sky_l); c:ell(211, 44, 8, 4, O.plant_l)
  baseboard(c, C"d9b896", C"ead0b4", C"b8956f")
  for y = FLOOR_Y, RH - 1 do
    for x = 0, RW - 1 do c:px(x, y, (((x // 12) + ((y - FLOOR_Y) // 6)) % 2 == 0) and C"f0e2cc" or C"dcc8a8") end
  end
  doorway(c, wall, C"dcc0a4", C"b8956f")
  return c
end

local function meetingRoom()
  local c = canvas(RW, RH, 0)
  local wall = C"d9dcea"
  c:rect(0, 0, RW, BASE_Y, wall)
  -- wooden slat accent wall behind the table
  for x = 140, 280, 6 do c:rect(x, 30, 4, BASE_Y - 30, C"c9a882"); c:vl(x + 3, 30, BASE_Y - 1, C"a88660") end
  crown(c, C"eceef6", C"b4b9cc"); lights(c, C"fff6dc")
  baseboard(c, C"8e93aa", C"aab0c4", C"6f748c")
  carpet(c, C"7f7c9a", C"6e6b88")
  return c
end

-- ---------------------------------------------------------------- props

local function elevator()
  local c = canvas(102, 90)
  c:bevel(0, 0, 102, 90, O.steel_d, O.steel, C"6a7286")
  c:bevel(6, 6, 90, 84, O.steel, O.steel_l, O.steel_d)
  -- two sliding doors with a shine
  c:rect(10, 10, 40, 80, O.steel_l); c:rect(52, 10, 40, 80, O.steel_l)
  c:vl(50, 10, 89, O.steel_d); c:vl(51, 10, 89, C"6a7286")
  for i = 0, 10 do c:px(16 + i, 40 - i, P.w_l); c:px(58 + i, 40 - i, P.w_l) end
  c:rect(10, 10, 82, 2, O.steel)
  c:selout()
  return c
end

local function floorDisplay()
  local c = canvas(42, 13)
  c:bevel(0, 0, 42, 13, P.scr, P.scr_l, P.scr_d)
  c:rect(3, 3, 36, 7, O.led_bg)
  c:px(10, 4, O.led); c:hl(9, 11, 5, O.led); c:hl(8, 12, 6, O.led); c:vl(10, 7, 8, O.led)   -- up arrow
  c:text(22, 4, "1", O.led)
  c:selout()
  return c
end

local function plant()
  local c = canvas(19, 38)
  c:bevel(3, 26, 13, 12, O.pot, P.w_l, O.pot_d)
  c:rect(2, 26, 15, 2, O.pot_d)
  for i, l in ipairs({ { 5, 2, 9 }, { 9, 0, 8 }, { 13, 4, 10 }, { 7, 8, 11 }, { 11, 6, 12 } }) do
    c:capsule(l[1], l[2], 9.5, 25, 1.4, i % 2 == 0 and O.plant or O.plant_l)
  end
  c:selout()
  return c
end

local function desk()
  local c = canvas(128, 22)
  c:bevel(4, 4, 6, 18, P.wood, P.wood_l, P.wood_d)
  c:bevel(92, 4, 34, 18, P.wood, P.wood_l, P.wood_d)                        -- drawer unit
  c:inset(95, 7, 28, 6, P.wood_l, P.wood_hl, P.wood_d); c:rect(107, 9, 4, 1, P.g)
  c:inset(95, 14, 28, 6, P.wood_l, P.wood_hl, P.wood_d); c:rect(107, 16, 4, 1, P.g)
  c:bevel(0, 0, 128, 4, P.wood_l, P.wood_hl, P.wood)
  c:selout()
  return c
end

local function monitor()
  local c = canvas(38, 29)
  c:rect(16, 21, 6, 5, P.scr_l); c:rect(10, 26, 18, 3, P.scr)
  c:bevel(0, 0, 38, 22, P.scr, P.scr_l, P.scr_d)
  c:rect(2, 2, 34, 17, O.screen)
  for y = 5, 15, 3 do c:hl(5, 5 + (y * 7) % 20 + 6, y, O.screen_l) end
  c:rect(26, 5, 7, 6, O.screen_l)
  c:selout()
  return c
end

local function shelf()
  local c = canvas(51, 5)
  c:bevel(0, 0, 51, 3, P.wood_l, P.wood_hl, P.wood)
  c:rect(4, 3, 2, 2, P.wood_d); c:rect(45, 3, 2, 2, P.wood_d)
  c:selout()
  return c
end

local function officeWindow()
  local c = canvas(54, 38)
  c:bevel(0, 0, 54, 38, O.steel, O.steel_l, O.steel_d)
  c:rect(3, 3, 48, 32, C"bfe3f7")
  -- city view
  for _, b in ipairs({ { 3, 12, 20 }, { 15, 10, 14 }, { 25, 14, 22 }, { 39, 12, 17 } }) do
    c:rect(b[1], b[3], b[2], 35 - b[3], C"c9d6e6")
    for y = b[3] + 2, 31, 4 do for x = b[1] + 2, b[1] + b[2] - 3, 3 do c:px(x, y, O.glass_l) end end
  end
  -- blinds pulled halfway down
  c:rect(3, 3, 48, 10, P.w); for y = 4, 12, 2 do c:hl(3, 50, y, P.w_d) end
  c:rect(26, 3, 2, 32, O.steel)
  c:selout()
  return c
end

local function vending()
  local c = canvas(51, 99)
  c:bevel(0, 0, 51, 99, O.vend, O.vend_l, O.vend_d); c:round(0, 0, 51, 99)
  -- drinks behind glass
  c:rect(4, 6, 30, 60, O.glass_d)
  local cans = { P.b, P.yellow, P.green, P.r_l, P.w_l }
  for row = 0, 3 do
    for col = 0, 4 do
      local x, y = 6 + col * 6, 9 + row * 14
      c:rect(x, y, 4, 8, cans[(row + col) % #cans + 1]); c:hl(x, x + 3, y, P.w_l)
    end
    c:hl(4, 33, 18 + row * 14, O.steel)
  end
  -- side panel: price display, coin slot, buttons
  c:rect(37, 8, 11, 6, O.led_bg)
  c:rect(40, 20, 5, 9, O.steel); c:vl(42, 22, 27, P.scr)
  for y = 34, 54, 5 do c:rect(39, y, 7, 3, P.w_l) end
  -- pickup slot
  c:rect(6, 74, 28, 12, P.scr); c:rect(8, 76, 24, 3, P.scr_l)
  c:selout()
  return c
end

-- A coworker drawn on the protagonist's proportions (round head, leg-less body) so they read as one cast.
local function coworker()
  local c = canvas(40, 46)
  local hair, hairD, hairL = C"2f2a3a", C"1d1926", C"5a5470"
  local skin, skinD = C"ffe2cc", C"f6b99c"
  local top, topD = C"9b7cc4", C"7a5ca4"
  local function inEll(x, y, cx, cy, rx, ry) local dx, dy = (x - cx) / rx, (y - cy) / ry; return dx * dx + dy * dy <= 1 end
  for y = 29, 45 do
    local half = (y < 31) and 7 or ((y > 42) and (9 - (y - 42) * 2) or 9)
    for x = 20 - half, 19 + half do c:px(x, y, (x >= 18 + half) and topD or top) end
  end
  c:hl(17, 22, 30, P.w_l); c:px(19, 31, P.w_l); c:px(20, 31, P.w_l)        -- blouse collar
  for _, hx in ipairs({ 9, 31 }) do c:ell(hx, 36.5, 2.6, 2.6, skin) end
  c:shape(function(x, y) return inEll(x, y, 20, 18.5, 15, 12) end, skin, 4, 6, 35, 31)
  c:shape(function(x, y) return inEll(x, y, 20, 18.5, 15, 12) and x > 18 and not inEll(x + 1, y + 1, 20, 18.5, 15, 12) end, skinD, 4, 6, 35, 31)
  -- bob with a side part, falling to the jaw
  local function inHair(x, y)
    if not inEll(x, y, 20, 16, 17, 14) and not (y > 14 and y < 28 and (x < 7.5 or x > 32.5) and x > 2.5 and x < 37.5) then return false end
    if inEll(x, y, 21, 22, 12.5, 10) and y > 12 + math.abs(x - 15) * 0.25 then return false end
    return y < 28
  end
  c:shape(inHair, hair, 2, 0, 38, 29)
  c:shape(function(x, y) return inHair(x, y) and not inHair(x, y + 1) end, hairD, 2, 0, 38, 29)
  c:hl(11, 16, 6, hairL); c:hl(9, 11, 7, hairL)
  -- face: dot eyes looking down at her phone, blush
  c:rect(13, 20, 2, 3, P.out); c:rect(24, 20, 2, 3, P.out)
  c:hl(9, 11, 23, P.p_l); c:hl(27, 29, 23, P.p_l)
  c:hl(19, 20, 25, P.r)
  c:selout()
  return c
end

local function sofa()
  local c = canvas(48, 19)
  c:bevel(0, 4, 48, 11, O.sofa, O.sofa_l, O.sofa_d)
  c:bevel(4, 0, 40, 8, O.sofa_l, P.w_l, O.sofa)                              -- backrest
  c:vl(24, 1, 7, O.sofa_d)
  c:bevel(0, 3, 6, 12, O.sofa_d, O.sofa, C"3f5274"); c:bevel(42, 3, 6, 12, O.sofa_d, O.sofa, C"3f5274")
  c:rect(4, 15, 3, 4, P.wood_d); c:rect(41, 15, 3, 4, P.wood_d)
  c:selout()
  return c
end

local function whiteboard()
  local c = canvas(74, 48)
  c:bevel(0, 0, 74, 44, O.steel, O.steel_l, O.steel_d)
  c:rect(2, 2, 70, 40, P.w_l)
  -- doodles: an arrow chart and some notes
  c:line(8, 34, 20, 26, P.b); c:line(20, 26, 28, 30, P.b); c:line(28, 30, 40, 16, P.b)
  c:hl(37, 40, 16, P.b); c:vl(40, 16, 19, P.b)
  for y = 8, 14, 3 do c:hl(48, 66, y, P.m_l) end
  c:hl(48, 60, 22, P.r_l)
  c:bevel(6, 44, 62, 3, O.steel, O.steel_l, O.steel_d)                     -- marker tray
  c:rect(14, 42, 6, 2, P.r); c:rect(22, 42, 6, 2, P.b)
  c:selout()
  return c
end

local function meetingTable()
  local c = canvas(115, 22)
  c:bevel(10, 4, 6, 18, P.wood, P.wood_l, P.wood_d)
  c:bevel(99, 4, 6, 18, P.wood, P.wood_l, P.wood_d)
  c:bevel(4, 3, 107, 4, P.wood, P.wood_l, P.wood_d)
  c:bevel(0, 0, 115, 3, P.wood_l, P.wood_hl, P.wood)
  c:rect(30, 0, 8, 1, P.w_l); c:rect(70, 0, 10, 1, P.w_l)                   -- papers
  c:selout()
  return c
end

local function exitDoor()
  local c = canvas(38, 90)
  c:bevel(0, 0, 38, 90, P.wood_d, P.wood, C"4a2f1d")
  c:bevel(3, 3, 32, 87, P.wood, P.wood_l, P.wood_d)
  c:inset(7, 10, 24, 30, P.wood, P.wood_l, P.wood_d)
  c:rect(10, 13, 18, 24, O.glass)                                          -- small window
  c:rect(28, 46, 4, 3, P.g); c:px(28, 46, P.g_l)                           -- handle
  c:selout()
  return c
end

-- ---------------------------------------------------------------- jinxes (22 x 22)

-- The lit ring is red for a jinx floor and green, with a sparkle, for a lucky one (see P.jinx / P.luck).
local function elevatorButton(num, lucky)
  local c = canvas(22, 22)
  local ring = lucky and P.luck or P.jinx
  c:bevel(1, 0, 20, 22, O.steel, O.steel_l, O.steel_d)
  c:ell(11, 11, 8.5, 8.5, O.steel_d)
  c:ell(11, 10.5, 7.5, 7.5, ring)
  c:ell(11, 10.5, 5.5, 5.5, mix(ring, P.w_l, 0.6))
  c:text(11 - textWidth(num) // 2, 8, num, P.scr)
  if lucky then c:sparkle(18, 3) end
  c:selout()
  return c
end

-- "Going great today!": a speech bubble with a rising arrow.
local function bragBubble()
  local c = canvas(22, 22)
  c:ell(11, 9, 10, 8, P.w_l)
  c:shape(function(x, y) return y >= 15 and y <= 20 and x >= 4 and x <= 9 and x - 4 <= (20 - y) * 0.8 end, P.w_l)
  c:line(5, 13, 9, 9, O.green); c:line(9, 9, 12, 11, O.green); c:line(12, 11, 17, 5, O.green)
  c:hl(14, 17, 5, O.green); c:vl(17, 5, 8, O.green)
  c:selout()
  return c
end

local function redPen()
  local c = canvas(22, 22)
  c:bevel(2, 4, 16, 16, P.w_l, P.w_l, P.w_d)                                -- memo
  for y = 8, 16, 3 do c:hl(4, 14, y, P.m_l) end
  c:line(4, 12, 9, 12, P.r); c:line(9, 12, 11, 10, P.r)                     -- a name in red
  c:capsule(19, 2, 9, 16, 1.5, P.r)                                         -- the pen
  c:capsule(19, 2, 16.5, 5.5, 1.5, P.w_l)
  c:px(9, 16, P.scr)
  c:selout()
  return c
end

local function luckyCat()
  local c = canvas(22, 22)
  local white, ear = P.w_l, P.p
  c:ell(11, 16, 7, 6, white)                                                -- body
  c:ell(11, 8, 6.5, 5.5, white)                                             -- head
  c:shape(function(x, y) return y >= 1 and y <= 4 and ((x >= 5 and x <= 8 and x - 5 >= (4 - y) * 0.6) or (x >= 14 and x <= 17 and 17 - x >= (4 - y) * 0.6)) end, white)
  c:px(6, 3, ear); c:px(16, 3, ear)
  c:capsule(17, 13, 19, 6, 1.6, white)                                      -- the raised, beckoning paw
  c:hl(18, 19, 5, P.p_l)
  c:hl(6, 16, 13, P.r); c:ell(11, 14.5, 1.5, 1.5, P.g)                      -- collar and bell
  c:px(8, 8, P.scr); c:px(14, 8, P.scr)                                     -- eyes (closed-happy)
  c:hl(7, 9, 7, P.scr); c:hl(13, 15, 7, P.scr)
  c:px(11, 10, P.p)
  c:ell(8, 18, 2, 1.5, P.yellow)                                            -- a gold coin it holds
  c:selout()
  return c
end

local function priceTag(price, lucky)
  local c = canvas(22, 22)
  c:bevel(0, 5, 22, 12, P.scr, P.scr_l, P.scr_d)
  c:rect(2, 7, 18, 8, O.led_bg)
  c:text(2 + (18 - textWidth(price)) // 2, 8, price, lucky and P.luck or P.jinx)
  if lucky then c:sparkle(19, 3) end
  c:selout()
  return c
end

local function sneeze()
  local c = canvas(22, 22)
  -- a burst cloud with spray droplets
  for _, b in ipairs({ { 8, 10, 5 }, { 14, 8, 5 }, { 15, 14, 4.5 }, { 9, 15, 4 } }) do c:ell(b[1], b[2], b[3], b[3], P.w_l) end
  c:rect(10, 6, 2, 6, P.r); c:rect(10, 13, 2, 2, P.r)                       -- "!"
  c:selout()
  for _, d in ipairs({ { 2, 4 }, { 1, 9 }, { 3, 17 }, { 19, 3 }, { 20, 19 } }) do c:rect(d[1], d[2], 2, 2, P.sky_d) end
  return c
end

local function seats13()
  local c = canvas(22, 22)
  -- a folded name card on the table showing the head count
  c:shape(function(x, y) return y >= 5 and y <= 19 and x >= 1 and x <= 20 end, P.w_l)
  c:hl(1, 20, 5, P.w); c:rect(1, 17, 20, 3, P.w_d)
  c:text(1 + (20 - textWidth("13", 2, 2)) // 2, 6, "13", P.r_d, 2, 2)
  c:selout()
  return c
end

local function sales888()
  local c = canvas(22, 22)
  c:bevel(0, 2, 22, 18, P.w_l, P.w_l, P.w_d)
  c:rect(3, 13, 3, 5, O.green); c:rect(8, 10, 3, 8, O.green); c:rect(13, 7, 3, 11, O.green)
  c:text(5, 3, "888", P.g_d)
  c:selout()
  return c
end

-- ---------------------------------------------------------------- build
add("Room_Lobby", lobby())
add("Room_Office", officeFloor())
add("Room_BreakRoom", breakRoom())
add("Room_Meeting", meetingRoom())

add("Prop_Elevator", elevator())
add("Prop_Floor_Display", floorDisplay())
add("Prop_Plant", plant())
add("Prop_Desk", desk())
add("Prop_Monitor", monitor())
add("Prop_Shelf", shelf())
add("Prop_Office_Window", officeWindow())
add("Prop_Vending", vending())
add("Prop_Coworker", coworker())
add("Prop_Sofa", sofa())
add("Prop_Whiteboard", whiteboard())
add("Prop_Meeting_Table", meetingTable())
add("Prop_Exit_Door", exitDoor())

add("Jinx_Elevator_13", elevatorButton("13"))
add("Jinx_Elevator_4", elevatorButton("4"))
add("Jinx_Elevator_7", elevatorButton("7", true))
add("Jinx_KnockOnWood", bragBubble())
add("Jinx_RedPen", redPen())
add("Jinx_LuckyCat", luckyCat())
add("Jinx_Vending_666", priceTag("6.66"))
add("Jinx_Vending_777", priceTag("7.77", true))
add("Jinx_Sneeze", sneeze())
add("Jinx_Seats_13", seats13())
add("Jinx_Sales_888", sales888())

for _, name in ipairs(order) do lib.save(art[name], outDir, name) end
print("saved " .. #order .. " sprites to " .. outDir)

-- ---------------------------------------------------------------- previews
if not previewDir then return end

local function loadImage(path)
  if not path then return nil end
  local spr = app.open(path)
  if not spr then return nil end
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  img:drawSprite(spr, 1)
  spr:close()
  return img
end
local hero = loadImage(app.params["hero"])

local layouts = {
  { "Room_Lobby", {
    { "Prop_Elevator", 4.7, -1.15 }, { "Prop_Floor_Display", 4.7, 2.45 }, { "Prop_Plant", -7.2, -3.0 },
    { "Jinx_Elevator_13", 3.2, -0.35 }, { "HERO", -2.5, -2.3 } } },
  { "Room_Office", {
    { "Prop_Office_Window", -5.5, 2.0 }, { "Prop_Shelf", 6.5, 1.3 }, { "Prop_Monitor", 3.0, -1.8 }, { "Prop_Desk", 2.6, -3.5 },
    { "Jinx_RedPen", 1.3, -2.0 }, { "Jinx_LuckyCat", 6.5, 2.2 }, { "HERO", -0.6, -2.3 } } },
  { "Room_BreakRoom", {
    { "Prop_Vending", 5.0, -1.0 }, { "Prop_Sofa", -3.2, -3.6 }, { "Prop_Coworker", -6.2, -2.75 },
    { "Jinx_Vending_666", 5.0, 0.2 }, { "Jinx_Sneeze", -6.2, -0.4 }, { "HERO", -1.5, -2.3 } } },
  { "Room_Meeting", {
    { "Prop_Whiteboard", -4.6, 1.2 }, { "Prop_Meeting_Table", 2.4, -3.5 }, { "Prop_Exit_Door", 7.6, -1.15 },
    { "Jinx_Seats_13", 3.6, -1.9 }, { "Jinx_Sales_888", -4.6, 1.4 }, { "HERO", -1.4, -2.3 } } },
}

for _, l in ipairs(layouts) do
  local room = Image(art[l[1]].img)
  for _, p in ipairs(l[2]) do
    local a = p[1] == "HERO" and hero or art[p[1]].img
    if a then
      local yOff = p[1] == "HERO" and -7 / 16 or 0
      room:drawImage(a, Point(math.floor(RW / 2 + p[2] * PPU - a.width / 2 + 0.5), math.floor(RH / 2 - (p[3] + yOff) * PPU - a.height / 2 + 0.5)))
    end
  end
  lib.scaled(room, 3):saveAs(previewDir .. "/" .. l[1] .. "_mock.png")
end

local items = {}
for _, name in ipairs(order) do if not name:find("^Room_") then items[#items + 1] = name end end
local SW, pad = 400, 4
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
lib.scaled(sheet, 3):saveAs(previewDir .. "/daytime_sheet.png")
print("previews in " .. previewDir)
