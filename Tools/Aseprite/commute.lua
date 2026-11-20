-- Commute (STREET) art: four outdoor spots (alley -> construction sidewalk -> bus stop -> office entrance),
-- their props and jinxes. Same house style as morning.lua: 16 px per unit, flat colours with one light and
-- one dark tone, selective outline on everything in front of the background, no gradients or dithering.
-- Props are drawn at their placeholder box size (+1 px outline each side); backgrounds are 320 x 174 and
-- contain the street, the alley wall and a power line, with a clear sky: the sky and the city behind come
-- from two wide parallax layers shared by all four spots (Sky_Far, Sky_Near), so they run on unbroken while
-- the camera pans from spot to spot (RoomBuilder). Fore_Lamp is a dark lamp post in the foreground that sweeps
-- past the seams where the street itself changes. Jinxes fit in 22 x 22.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir for .aseprite files> [--script-param preview=<dir for PNG previews>] --script commute.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local pc, CLEAR, C, mix, P = lib.pc, lib.CLEAR, lib.C, lib.mix, lib.P
local canvas, textWidth = lib.canvas, lib.textWidth
local PPU = 16

local S = {
  sky = C"bfe3f7", sky_l = C"dff2fb", sky_h = C"fff2d6",
  far = C"c9d6e6", far_d = C"b3c3d8",
  asphalt = C"7d8090", asphalt_d = C"656878", asphalt_l = C"9396a4",
  walk = C"cfcfd6", walk_d = C"aeaeb8", walk_l = C"e6e6ec", curb = C"b8b8c2",
  brick = C"c0725e", brick_d = C"94503f", brick_l = C"d98e78", mortar = C"e3c9bc",
  stucco = C"e6dccb", stucco_d = C"cfc2ad",
  green = C"5aa66a", green_d = C"3f7d4f", green_l = C"7ec98a",
  bus = C"4fae7a", bus_d = C"3a8a5e", bus_l = C"7ccf9c",
  steel = C"9aa2b4", steel_d = C"7a8296", steel_l = C"c3cad8",
  yellow = C"f2c84b", yellow_d = C"c89a2a", orange = C"f0883a", orange_d = C"c0642a",
  glass = C"a9d8ee", glass_d = C"86bcd8", glass_l = C"d8f0fa",
  wire = C"3a3442", led = C"ffb347", led_bg = C"262330",
}

local art, order = {}, {}
local function add(name, c) art[name] = c; order[#order + 1] = name end

-- ---------------------------------------------------------------- backgrounds (320 x 174, no outline)
local RW, RH, GROUND = 320, 174, 151

local function cloud(c, x, y, w)
  c:ell(x, y, w, w * 0.45, P.w_l); c:ell(x - w * 0.45, y + 1, w * 0.55, w * 0.35, P.w_l); c:ell(x + w * 0.5, y + 1, w * 0.5, w * 0.32, P.w_l)
end

-- A row of distant buildings: { x, width, top row }
local function skyline(c, blocks, col, colD, windowCol)
  for _, b in ipairs(blocks) do
    c:rect(b[1], b[3], b[2], GROUND - b[3], col)
    c:vl(b[1] + b[2] - 1, b[3], GROUND - 1, colD)
    if windowCol then
      for y = b[3] + 5, GROUND - 16, 9 do
        for x = b[1] + 4, b[1] + b[2] - 7, 8 do c:rect(x, y, 4, 4, windowCol) end
      end
    end
  end
end

local function sidewalkAndRoad(c, roadFrom)
  for y = GROUND, RH - 1 do
    if y < roadFrom then
      for x = 0, RW - 1 do c:px(x, y, ((x % 24 == 0) or ((y - GROUND) % 9 == 8)) and S.walk_d or S.walk) end
    else
      c:hl(0, RW - 1, y, S.asphalt)
    end
  end
  c:hl(0, RW - 1, GROUND, S.walk_l)
  if roadFrom < RH then
    c:rect(0, roadFrom, RW, 2, S.curb); c:hl(0, RW - 1, roadFrom + 2, S.asphalt_d)
    for x = 6, RW - 1, 40 do c:rect(x, RH - 5, 20, 2, P.w) end
  end
end

-- A power line sagging between x0 and x1 (default: across the whole spot, between poles off-screen).
local function powerLine(c, y, x0, x1)
  x0, x1 = x0 or 0, x1 or RW - 1
  local mid, half = (x0 + x1) / 2, (x1 - x0) / 2
  for x = x0, x1 do
    local t = (x - mid) / half
    c:px(x, math.floor(y + 4 - t * t * 4 + 0.5), S.wire)
  end
end

-- Every spot's street meets the next one's at the same height: the road starts at this row.
local ROAD_Y = 160

local function alley()
  local c = canvas(RW, RH, 0)
  -- back wall of the alley: stucco with windows, a drainpipe and an AC unit; the sky above it is the parallax sky
  c:rect(0, 34, RW, GROUND - 34, S.stucco)
  c:hl(0, RW - 1, 34, S.stucco_d); c:rect(0, 35, RW, 3, mix(S.stucco, S.stucco_d, 0.5))
  for _, x in ipairs({ 120, 176, 232 }) do
    c:rect(x, 56, 24, 30, S.glass_d); c:rect(x + 2, 58, 20, 26, S.glass); c:rect(x + 11, 58, 2, 26, S.stucco)
    c:rect(x - 2, 86, 28, 3, S.stucco_d)
  end
  c:rect(204, 98, 26, 16, P.m_l); c:hl(204, 229, 113, P.m); for x = 207, 227, 3 do c:vl(x, 101, 110, P.m) end
  c:rect(300, 38, 4, GROUND - 38, P.m); c:vl(303, 38, GROUND - 1, P.m_d)
  for y = 120, GROUND - 1 do c:hl(0, RW - 1, y, y < 122 and S.stucco_d or mix(S.stucco, S.stucco_d, 0.5)) end
  -- the building's corner at the right edge, where the alley opens onto the street and the city shows
  c:rect(RW - 6, 34, 6, GROUND - 34, S.stucco_d); c:vl(RW - 6, 34, GROUND - 1, mix(S.stucco_d, S.wire, 0.25))
  powerLine(c, 58, 0, 280)                       -- ends at the pole (Prop_Pole, x 7.5)
  -- asphalt in the alley, then the street's sidewalk and road from the curb on
  local curb = 288
  sidewalkAndRoad(c, ROAD_Y)
  for y = GROUND + 1, RH - 1 do c:hl(0, curb - 1, y, S.asphalt) end
  c:hl(0, curb - 1, GROUND, S.asphalt_l)
  c:vl(curb, GROUND, RH - 1, S.curb); c:vl(curb + 1, GROUND, RH - 1, S.walk_d)
  c:line(40, 160, 52, 166, S.asphalt_d); c:line(52, 166, 60, 163, S.asphalt_d)
  c:ell(200, 165, 12, 3, S.asphalt_d); c:ell(200, 164.5, 10, 2, mix(S.asphalt, S.asphalt_d, 0.5))
  return c
end

local function sidewalkSpot()
  local c = canvas(RW, RH, 0)
  sidewalkAndRoad(c, ROAD_Y)
  return c
end

local function busStopSpot()
  local c = canvas(RW, RH, 0)
  sidewalkAndRoad(c, ROAD_Y)
  return c
end

local function officePlaza()
  local c = canvas(RW, RH, 0)
  -- the street carries on for a few steps, then the plaza's paving starts at a kerb
  local edge = 40
  sidewalkAndRoad(c, ROAD_Y)
  for y = GROUND, RH - 1 do
    for x = edge, RW - 1 do c:px(x, y, (((x // 16) + ((y - GROUND) // 8)) % 2 == 0) and C"e7dcc6" or C"d8caae") end
  end
  c:hl(edge, RW - 1, GROUND, C"f2ead8")
  c:vl(edge, GROUND, RH - 1, C"b8ab90")
  return c
end

-- ---------------------------------------------------------------- parallax layers
-- Wider than a spot, drawn behind all four and moved by RoomBuilder at a fraction of the camera's speed.
-- Both stop above the street (GROUND), which belongs to the spots.

-- Sky, clouds and the far, pale towers. 480 px: enough for the slow drift over the whole commute.
local FAR_W, NEAR_W = 480, 720
local function skyFar()
  local c = canvas(FAR_W, RH, 0)
  for y = 0, GROUND - 1 do
    c:hl(0, FAR_W - 1, y, y < 70 * 0.55 and S.sky or (y < 70 * 0.85 and S.sky_l or S.sky_h))
  end
  for _, k in ipairs({ { 50, 16, 13 }, { 210, 26, 10 }, { 330, 14, 12 }, { 440, 24, 9 } }) do cloud(c, k[1], k[2], k[3]) end
  local far = { { -4, 46, 70 }, { 40, 36, 52 }, { 74, 52, 80 }, { 124, 40, 46 }, { 162, 58, 66 }, { 218, 38, 40 }, { 254, 70, 74 } }
  local blocks = {}
  for _, off in ipairs({ 0, 320 }) do for _, b in ipairs(far) do blocks[#blocks + 1] = { b[1] + off, b[2], b[3] } end end
  skyline(c, blocks, S.far, S.far_d, nil)
  return c
end

-- The nearer city blocks with lit windows, transparent above them. 720 px.
local function skyNear()
  local c = canvas(NEAR_W, RH, 0)
  local near = { { 6, 54, 96 }, { 66, 40, 84 }, { 112, 60, 104 }, { 178, 44, 90 }, { 228, 62, 100 } }
  local blocks = {}
  for _, off in ipairs({ 0, 300, 600 }) do for _, b in ipairs(near) do blocks[#blocks + 1] = { b[1] + off, b[2], b[3] } end end
  skyline(c, blocks, mix(S.far, P.b_l, 0.35), mix(S.far_d, P.b, 0.3), mix(S.glass, P.w_l, 0.3))
  return c
end

-- A street lamp right in front of the camera, nearly a silhouette. It sweeps past the seams where the street
-- itself changes (alley -> sidewalk, bus stop -> plaza), so the change happens behind it.
local function foreLamp()
  local w = 34
  local c = canvas(w, RH, 0)
  local dark, edge = C"3b3846", C"57536a"
  local px = 12                                  -- the post: x 12..19
  c:rect(px, 22, 8, RH - 22, dark); c:vl(px, 22, RH - 1, edge)
  c:rect(px - 3, RH - 14, 14, 14, dark); c:hl(px - 3, px + 10, RH - 14, edge)  -- base
  c:rect(px - 1, 60, 10, 3, dark)                -- collar
  c:rect(px + 2, 14, 18, 4, dark); c:hl(px + 2, px + 19, 14, edge)            -- arm
  c:rect(px + 14, 18, 10, 5, dark); c:hl(px + 15, px + 22, 22, C"fff2c4")     -- lamp head with a lit edge
  return c
end

-- ---------------------------------------------------------------- props

local function pole()
  local c = canvas(24, 118)
  c:bevel(9, 0, 7, 118, C"9a8a78", C"b8a894", C"786a5a")
  for y = 30, 110, 16 do c:hl(9, 15, y, C"786a5a") end
  c:bevel(0, 24, 24, 3, C"786a5a", C"9a8a78", C"5c5044")                     -- crossbar on the power line
  for _, x in ipairs({ 2, 20 }) do c:rect(x, 21, 2, 3, P.w); c:px(x, 21, P.w_d) end
  c:rect(10, 56, 5, 6, P.yellow)                                              -- pole number plate
  c:selout()
  return c
end

local function brickWall()
  local c = canvas(80, 90)
  c:rect(0, 4, 80, 86, S.mortar)
  for row = 0, 13 do
    local y = 6 + row * 6
    local off = (row % 2) * 6
    for x = -off, 79, 12 do
      local x0, x1 = math.max(0, x), math.min(79, x + 10)
      if x1 > x0 then
        c:rect(x0, y, x1 - x0 + 1, 5, S.brick)
        c:hl(x0, x1, y, S.brick_l); c:hl(x0, x1, y + 4, S.brick_d)
      end
    end
  end
  c:bevel(0, 0, 80, 5, S.stucco, P.w_l, S.stucco_d)
  c:bevel(46, 26, 16, 20, P.w_l, P.w_l, P.w_d)                              -- old poster
  c:rect(49, 30, 10, 6, P.r_l); for y = 39, 43, 2 do c:hl(49, 58, y, P.m_l) end
  c:selout()
  return c
end

local function trashBin()
  local c = canvas(20, 22)
  c:bevel(2, 5, 16, 17, S.green, S.green_l, S.green_d)
  for x = 5, 15, 4 do c:vl(x, 8, 19, S.green_d) end
  c:bevel(0, 3, 20, 3, S.green_l, P.w_l, S.green_d)
  c:ell(9, 2.5, 4, 2.5, P.scr_l); c:px(12, 0, P.scr_l)                        -- a bag poking out
  c:selout()
  return c
end

local function scaffold()
  local c = canvas(144, 112)
  -- green safety net behind the frame on the upper level
  c:rect(4, 6, 136, 46, mix(S.green, P.w_l, 0.25))
  for y = 9, 50, 4 do c:hl(4, 139, y, mix(S.green, S.green_d, 0.5)) end
  -- frame
  for _, x in ipairs({ 2, 48, 94, 138 }) do c:bevel(x, 0, 4, 112, S.yellow, P.yellow, S.yellow_d) end
  for _, y in ipairs({ 0, 52, 106 }) do
    c:bevel(0, y, 144, 4, S.yellow, P.yellow, S.yellow_d)
  end
  -- plank deck with hazard stripes
  c:rect(0, 56, 144, 5, P.wood_l); c:hl(0, 143, 60, P.wood_d)
  for x = 0, 143, 8 do c:rect(x, 62, 4, 3, P.scr); c:rect(x + 4, 62, 4, 3, S.yellow) end
  -- cross braces on the lower level
  c:line(6, 64, 47, 104, S.yellow_d); c:line(98, 104, 137, 64, S.yellow_d)
  c:selout()
  return c
end

local function cone()
  local c = canvas(13, 19)
  local function half(y) return 1 + (y - 1) * 0.28 end
  local function inCone(x, y) return y >= 1 and y <= 16 and math.abs(x - 6.5) <= half(y) end
  local function stripe(y) y = math.floor(y); return (y >= 6 and y <= 7) or (y >= 11 and y <= 12) end   -- shape passes pixel centres
  local function shade(x, y) return inCone(x, y) and x - 6.5 > half(y) - 1.5 end   -- right edge, inside the cone
  c:shape(inCone, S.orange)
  c:shape(function(x, y) return inCone(x, y) and stripe(y) end, P.w_l)
  c:shape(function(x, y) return shade(x, y) and not stripe(y) end, S.orange_d)
  c:shape(function(x, y) return shade(x, y) and stripe(y) end, P.w_d)
  -- square rubber base with a lighter top lip
  c:rect(0, 16, 13, 3, S.orange_d); c:hl(1, 11, 16, S.orange)
  c:selout()
  return c
end

-- City bus seen from the side, nose on the left (it pulls up toward the protagonist).
local function bus()
  local c = canvas(134, 86)
  c:bevel(0, 6, 134, 66, S.bus, S.bus_l, S.bus_d); c:round(0, 6, 134, 66); c:round(1, 7, 132, 64)
  c:rect(0, 4, 128, 3, S.bus_l)                                               -- roof
  c:rect(2, 2, 40, 3, S.bus_d)                                                -- roof unit
  c:rect(0, 50, 134, 6, P.w_l)                                                -- white stripe
  -- windscreen and side windows
  c:rect(3, 14, 14, 30, S.glass); c:rect(3, 14, 14, 4, S.glass_l)
  for x = 38, 124, 20 do c:rect(x, 16, 16, 20, S.glass); c:rect(x, 16, 16, 3, S.glass_l) end
  -- front door
  c:rect(20, 14, 14, 50, S.glass_d); c:vl(27, 14, 63, S.bus_d); c:rect(20, 14, 14, 3, S.glass)
  -- destination panel (the route number jinx appears on the side above the windows)
  c:rect(4, 8, 12, 4, S.led_bg)
  -- wheels
  for _, x in ipairs({ 26, 108 }) do
    c:ell(x, 74, 10, 10, S.bus_d, function(_, y) return y < 74 end)
    c:ell(x, 74, 8.5, 8.5, P.scr)
    c:ell(x, 74, 4, 4, S.steel); c:rect(x - 1, 73, 2, 2, S.steel_d)
  end
  c:rect(0, 62, 4, 4, P.yellow); c:rect(130, 60, 4, 6, P.r)                  -- lights
  c:selout()
  return c
end

local function busStopSign()
  local c = canvas(24, 128)
  c:bevel(10, 20, 4, 108, S.steel, S.steel_l, S.steel_d)
  c:ell(12, 11, 11, 11, P.w_l); c:ell(12, 11, 9, 9, P.b)
  -- a tiny bus pictogram
  c:rect(6, 7, 12, 8, P.w_l); c:rect(7, 8, 4, 3, P.b); c:rect(12, 8, 5, 3, P.b)
  c:rect(7, 15, 2, 2, P.w_l); c:rect(15, 15, 2, 2, P.w_l)
  c:bevel(4, 40, 16, 22, P.w_l, P.w_l, P.w_d)                                 -- timetable
  for y = 44, 58, 3 do c:hl(6, 17, y, P.m_l) end
  c:selout()
  return c
end

local function bench()
  local c = canvas(48, 12)
  c:rect(4, 6, 3, 6, S.steel_d); c:rect(41, 6, 3, 6, S.steel_d)
  c:bevel(0, 3, 48, 3, P.wood_l, P.wood_hl, P.wood)
  c:bevel(0, 0, 48, 2, P.wood_l, P.wood_hl, P.wood)
  c:rect(6, 2, 2, 1, S.steel_d); c:rect(40, 2, 2, 1, S.steel_d)
  c:selout()
  return c
end

local function officeBuilding()
  local c = canvas(144, 154)
  c:bevel(0, 0, 144, 154, C"d7dde8", C"eef1f6", C"b6bfce")
  c:rect(0, 0, 144, 4, C"b6bfce")
  for y = 10, 92, 14 do
    for x = 8, 130, 18 do
      c:rect(x, y, 12, 9, S.glass); c:rect(x, y, 12, 2, S.glass_l); c:vl(x + 6, y, y + 8, S.glass_d)
    end
  end
  -- ground floor: glass lobby wall around the entrance
  c:rect(0, 104, 144, 50, S.glass_d)
  for x = 0, 143, 16 do c:vl(x, 104, 153, C"b6bfce") end
  c:rect(0, 102, 144, 3, C"b6bfce")
  c:selout()
  return c
end

local function officeSign()
  local c = canvas(54, 14)
  c:bevel(0, 0, 54, 14, P.scr, P.scr_l, P.scr_d)
  c:text(math.floor((54 - textWidth("OFFICE")) / 2), 4, "OFFICE", P.w_l)
  c:selout()
  return c
end

local function glassDoor()
  local c = canvas(48, 90)
  c:bevel(0, 0, 48, 90, S.steel, S.steel_l, S.steel_d)
  for _, x in ipairs({ 3, 25 }) do
    c:rect(x, 3, 20, 87, S.glass)
    c:rect(x, 3, 20, 4, S.glass_l)
    for i = 0, 7 do c:px(x + 4 + i, 30 - i, S.glass_l); c:px(x + 7 + i, 30 - i, S.glass_l) end
  end
  c:rect(20, 40, 2, 14, S.steel_d); c:rect(26, 40, 2, 14, S.steel_d)        -- handles
  c:selout()
  return c
end

local function planter()
  local c = canvas(38, 19)
  c:bevel(0, 6, 38, 13, C"a9a2a0", C"c8c2be", C"88807e")
  c:hl(1, 36, 9, C"88807e")
  for x = 2, 35, 3 do c:vl(x, 2 + (x % 2), 6, S.green); c:px(x + 1, 3, S.green_l) end
  c:rect(1, 5, 36, 2, S.green_d)
  c:selout()
  return c
end

-- ---------------------------------------------------------------- jinxes (22 x 22)

local function blackCat()
  local c = canvas(22, 22)
  local fur, furL = C"2e2a3a", C"4a4560"
  c:ell(11, 15, 7, 6, fur)                                                    -- body
  c:ell(11, 8, 6, 5.5, fur)                                                   -- head
  c:shape(function(x, y) return y >= 1 and y <= 4 and ((x >= 5 and x <= 8 and x - 5 >= (4 - y) * 0.5) or (x >= 14 and x <= 17 and 17 - x >= (4 - y) * 0.5)) end, fur)
  c:capsule(17, 19, 20, 12, 1.3, fur)                                         -- tail
  c:hl(8, 10, 5, furL); c:px(15, 13, furL)
  c:rect(7, 8, 2, 2, P.yellow); c:rect(13, 8, 2, 2, P.yellow)
  c:px(8, 8, P.scr_d); c:px(14, 8, P.scr_d)
  c:px(11, 10, P.p)
  c:selout()
  return c
end

local function magpie(c, x, y, s)
  s = s or 1
  local black, white, blue = C"262434", P.w_l, C"3f5aa0"
  c:ell(x, y, 4.5 * s, 3.5 * s, black)                                        -- body
  c:ell(x + 1, y + 1, 2.5 * s, 2 * s, white)                                  -- white belly
  c:ell(x - 3.5 * s, y - 2.5 * s, 2.5 * s, 2.3 * s, black)                    -- head
  c:px(math.floor(x - 4 * s), math.floor(y - 3 * s), white)                   -- eye glint
  c:hl(math.floor(x - 6.5 * s), math.floor(x - 6 * s), math.floor(y - 2 * s), C"3a3442") -- beak
  c:capsule(x + 3 * s, y, x + 8 * s, y - 2.5 * s, 1.1 * s, blue)              -- long tail
  c:hl(math.floor(x - 1), math.floor(x + 2), math.floor(y - 1 * s), blue)     -- wing sheen
  c:vl(math.floor(x), math.floor(y + 3.5 * s), math.floor(y + 4.5 * s), C"3a3442")
end

local function magpieOne()
  local c = canvas(22, 22)
  magpie(c, 10, 12, 1.15)
  c:selout()
  return c
end

local function magpieTwo()
  local c = canvas(22, 22)
  magpie(c, 6, 13, 0.85); magpie(c, 15, 11, 0.85)
  c:selout()
  return c
end

local function ladder()
  local c = canvas(22, 22)
  c:capsule(4, 21, 11, 1, 1.0, P.wood_l)
  c:capsule(11, 21, 17, 1, 1.0, P.wood_l)
  for i = 1, 4 do
    local t = i / 5
    local y = 21 - t * 20
    c:line(math.floor(4 + 7 * t + 0.5), math.floor(y), math.floor(11 + 6 * t + 0.5), math.floor(y), P.wood)
  end
  c:selout()
  return c
end

-- Heads (lucky) is bright gold with a sparkle; tails (jinx) is a dull, tarnished copper.
local function coin(heads)
  local c = canvas(22, 22)
  local d, m, l = P.g_d, P.g, P.g_l
  if not heads then d, m, l = C"6e5a3e", C"9c8460", C"b8a07a" end
  c:ell(11, 11, 8, 8, d)
  c:ell(11, 10.5, 7.5, 7.5, m)
  c:ell(11, 10.5, 5.5, 5.5, l, function(x, y) return (x - 11) ^ 2 + (y - 10.5) ^ 2 > 20 end)
  if heads then
    -- a little profile
    c:ell(11.5, 9, 2.5, 3, d); c:rect(10, 11, 4, 3, d); c:px(9, 9, d)
    c:px(7, 6, P.w_l); c:px(8, 5, P.w_l)
    c:sparkle(18, 3)
  else
    c:text(9, 8, "1", d)
    c:px(7, 13, d); c:px(15, 13, d)
  end
  c:selout()
  return c
end

-- `lucky` lights the number green with a sparkle; otherwise it is red (see P.jinx / P.luck).
local function routeSign(num, lucky)
  local c = canvas(22, 22)
  c:bevel(0, 4, 22, 14, P.scr, P.scr_l, P.scr_d)
  c:rect(2, 6, 18, 10, S.led_bg)
  c:text(2 + (18 - textWidth(num, 2, 2)) // 2, 6, num, lucky and P.luck or P.jinx, 2, 2)
  if lucky then c:sparkle(19, 2) end
  c:selout()
  return c
end

local function crack()
  local c = canvas(22, 22)
  c:bevel(0, 6, 22, 12, S.walk, S.walk_l, S.walk_d)
  c:line(1, 10, 6, 12, P.scr); c:line(6, 12, 10, 9, P.scr); c:line(10, 9, 15, 13, P.scr); c:line(15, 13, 20, 11, P.scr)
  c:line(10, 9, 11, 7, P.scr); c:line(15, 13, 16, 16, P.scr)
  c:selout()
  return c
end

-- ---------------------------------------------------------------- build
add("Room_Alley", alley())
add("Room_Sidewalk", sidewalkSpot())
add("Room_BusStop", busStopSpot())
add("Room_OfficePlaza", officePlaza())
add("Sky_Far", skyFar())
add("Sky_Near", skyNear())
add("Fore_Lamp", foreLamp())

add("Prop_Pole", pole())
add("Prop_Brick_Wall", brickWall())
add("Prop_Trash", trashBin())
add("Prop_Scaffold", scaffold())
add("Prop_Cone", cone())
add("Prop_Bus", bus())
add("Prop_Bus_Stop", busStopSign())
add("Prop_Bench", bench())
add("Prop_Office_Building", officeBuilding())
add("Prop_Office_Sign", officeSign())
add("Prop_Glass_Door", glassDoor())
add("Prop_Planter", planter())

add("Jinx_BlackCat", blackCat())
add("Jinx_Magpie_One", magpieOne())
add("Jinx_Magpie_Two", magpieTwo())
add("Jinx_Ladder", ladder())
add("Jinx_Coin_Tails", coin(false))
add("Jinx_Coin_Heads", coin(true))
add("Jinx_Bus_44", routeSign("44"))
add("Jinx_Bus_77", routeSign("77", true))
add("Jinx_Crack", crack())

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
local clover = loadImage(app.params["clover"])
local hero = loadImage(app.params["hero"])

local layouts = {
  { "Room_Alley", {
    { "Prop_Pole", 7.5, -0.5 }, { "Prop_Brick_Wall", -6.5, -1.4 }, { "Prop_Trash", 0.2, -3.5 },
    { "Jinx_BlackCat", 2.5, -3.3 }, { "Jinx_Magpie_One", 4.5, 2.4 }, { "HERO", -3.5, -2.3 } } },
  { "Room_Sidewalk", {
    { "Prop_Scaffold", 2.5, -0.45 }, { "Prop_Cone", -7.0, -3.6 }, { "Prop_Cone", 7.5, -3.6 },
    { "Jinx_Ladder", 1.0, -1.4 }, { "Jinx_Coin_Tails", 4.5, -3.5 }, { "HERO", -3.5, -2.3 } } },
  { "Room_BusStop", {
    { "Prop_Bus", 5.2, -2.5 }, { "Prop_Bus_Stop", -5.0, -0.2 }, { "Prop_Bench", -5.5, -3.7 },
    { "Jinx_Bus_44", 4.8, -1.3 }, { "Jinx_Magpie_Two", -6.5, 2.4 }, { "HERO", -2.5, -2.3 } } },
  { "Room_OfficePlaza", {
    { "Prop_Office_Building", 4.5, 0.6 }, { "Prop_Office_Sign", 5.5, 2.6 }, { "Prop_Glass_Door", 5.5, -1.4 }, { "Prop_Planter", -6.8, -3.6 },
    { "Jinx_Crack", 1.8, -3.5 }, { "CLOVER", -6.8, -2.2 }, { "HERO", -2.8, -2.3 } } },
}

for _, l in ipairs(layouts) do
  local room = Image(art[l[1]].img)
  for _, p in ipairs(l[2]) do
    local a
    if p[1] == "HERO" then a = hero elseif p[1] == "CLOVER" then a = clover else a = art[p[1]].img end
    if a then
      local yOff = p[1] == "HERO" and -7 / 16 or 0
      room:drawImage(a, Point(math.floor(RW / 2 + p[2] * PPU - a.width / 2 + 0.5), math.floor(RH / 2 - (p[3] + yOff) * PPU - a.height / 2 + 0.5)))
    end
  end
  lib.scaled(room, 3):saveAs(previewDir .. "/" .. l[1] .. "_mock.png")
end

local items = {}
for _, name in ipairs(order) do if not name:find("^Room_") and not name:find("^Sky_") then items[#items + 1] = name end end
local SW, pad = 420, 4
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
lib.scaled(sheet, 3):saveAs(previewDir .. "/commute_sheet.png")
print("previews in " .. previewDir)
