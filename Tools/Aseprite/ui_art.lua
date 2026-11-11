-- UI illustrations that sit on top of the frames drawn by ui.lua (PNG, imported at 16 PPU by
-- Assets/Editor/UiArtImporter.cs). Same house pixel style as the world art.
--
--   UI_Icon_Morning / _Commute / _Daytime   time-slot icons for the HUD chip
--   UI_Icon_Luck                            a gold horseshoe next to the luck meter
--   UI_BarFill                              the luck meter fill (greys, tinted by code; 9-slice)
--   UI_Up_BigHand / _Wings / _Eye / _Charm  Fairy's Rest upgrade icons
--   UI_Ticket                               lottery ticket paper behind the drawn numbers (tiled 9-slice)
--   UI_Ball                                 a dark lottery ball behind each digit
--   UI_Stamp                                the red grade stamp on the ticket
--   UI_Title_Hero / UI_Title_Fairy          the two characters on the title card (composited from their parts)
--
-- Usage:
--   Aseprite.exe -b --script-param out=<Assets/Art/UI> --script-param art=<Assets/Art/Aseprite> [--script-param preview=<dir>] --script ui_art.lua

local outDir = app.params["out"]
local artDir = app.params["art"]
local previewDir = app.params["preview"]
assert(outDir and artDir, "missing --script-param out=<dir> / art=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local C, P, CLEAR, mix, canvas = lib.C, lib.P, lib.CLEAR, lib.mix, lib.canvas

local art, order = {}, {}
local function add(name, img) art[name] = img; order[#order + 1] = name end

local GOLD, GOLD_D, GOLD_L = C"ffd84a", C"d9a12c", C"fff2a6"
local MINT, MINT_D = C"cdf7a0", C"8fd65a"
local LEAF, LEAF_D, LEAF_L = C"5cc46a", C"3e9a50", C"8ee08c"

-- ---------------------------------------------------------------- HUD icons (14 x 14)
local function iconMorning()
  local c = canvas(14, 14)
  c:ell(7, 10, 5, 5, GOLD, function(_, y) return y < 10 end)
  c:ell(6.5, 9, 2.5, 2, GOLD_L, function(_, y) return y < 10 end)
  for _, r in ipairs({ { 7, 1, 7, 3 }, { 1, 5, 2, 6 }, { 13, 5, 12, 6 }, { 3, 2, 4, 3 }, { 11, 2, 10, 3 } }) do c:line(r[1], r[2], r[3], r[4], P.sun_d) end
  c:rect(0, 10, 14, 2, C"f0883a"); c:hl(0, 13, 12, C"c0642a")
  c:selout()
  return c.img
end

local function iconCommute()
  local c = canvas(14, 14)
  c:bevel(0, 2, 14, 9, C"4fae7a", C"7ccf9c", C"3a8a5e"); c:round(0, 2, 14, 9)
  c:rect(1, 4, 3, 3, P.sky); for x = 5, 12, 3 do c:rect(x, 4, 2, 3, P.sky) end
  c:hl(0, 13, 8, P.w_l)
  c:ell(3.5, 11.5, 1.8, 1.8, P.scr); c:ell(10.5, 11.5, 1.8, 1.8, P.scr)
  c:selout()
  return c.img
end

local function iconDaytime()
  local c = canvas(14, 14)
  c:bevel(2, 0, 10, 14, C"d7dde8", C"eef1f6", C"b6bfce")
  for y = 2, 9, 3 do for x = 4, 9, 3 do c:rect(x, y, 2, 2, P.sky_d) end end
  c:rect(6, 11, 2, 3, P.wood)
  c:selout()
  return c.img
end

local function iconLuck()
  local c = canvas(14, 14)
  local function inShoe(x, y)
    local d = math.sqrt((x - 7) ^ 2 + (y - 7.5) ^ 2)
    if y >= 7.5 then return d <= 6 and d >= 3 end
    return y >= 1 and ((x >= 1 and x <= 4) or (x >= 10 and x <= 13))
  end
  c:shape(inShoe, GOLD)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x + 1, y) or not inShoe(x, y + 1)) end, GOLD_D)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x - 1, y) or not inShoe(x, y - 1)) end, GOLD_L)
  c:px(2, 4, GOLD_D); c:px(11, 4, GOLD_D)
  c:selout(C"6a4614")
  return c.img
end

-- The luck meter fill: greys so the code can tint it; a bright lip on top, a darker base.
local function barFill()
  local img = Image(6, 6, ColorMode.RGB)
  img:clear(CLEAR)
  local rows = { C"ffffff", C"ffffff", C"e6e6e6", C"e6e6e6", C"c2c2c2", C"9e9e9e" }
  for y = 0, 5 do for x = 0, 5 do img:drawPixel(x, y, rows[y + 1]) end end
  return img
end

-- ---------------------------------------------------------------- upgrade icons (18 x 18)
local function upBigHand()
  local c = canvas(18, 18)
  for i, x in ipairs({ 5, 8, 11, 14 }) do c:capsule(x, ({ 4, 2, 2.5, 5 })[i], x, 10, 1.4, C"e8ffc6") end
  c:capsule(2, 10, 4, 13, 1.4, C"e8ffc6")
  c:ell(9, 12.5, 6, 4.5, C"e8ffc6")
  c:shape(function(x, y) return c:opaque(x, y) and (not c:opaque(x + 1, y) or not c:opaque(x, y + 1)) end, C"b6ec84")
  c:selout(C"3f7a2a")
  -- "bigger" corner ticks
  for _, p in ipairs({ { 0, 0, 1, 1 }, { 17, 0, -1, 1 } }) do c:px(p[1], p[2], GOLD); c:px(p[1] + p[3], p[2], GOLD); c:px(p[1], p[2] + p[4], GOLD) end
  return c.img
end

local function upWings()
  local c = canvas(18, 18)
  local wing, rim = C"e6f9ff", C"9fdcf2"
  for _, s in ipairs({ -1, 1 }) do
    c:ell(9 + s * 4.5, 6.5, 4, 5, wing); c:ell(9 + s * 3.5, 13, 3, 2.5, wing)
    c:line(9, 9, math.floor(9 + s * 6), 3, rim)
  end
  c:ell(9, 9.5, 2, 2.5, MINT)
  c:selout(C"4a7d96")
  -- speed lines
  c:hl(0, 2, 15, P.w_l); c:hl(0, 3, 17, P.w_l); c:hl(15, 17, 15, P.w_l)
  return c.img
end

local function upEye()
  local c = canvas(18, 18)
  c:shape(function(x, y) return (math.abs(x - 9) / 8.5) ^ 1.6 + (math.abs(y - 9) / 5) ^ 1.6 <= 1 end, P.w_l)
  c:ell(9, 9, 3.6, 3.6, LEAF); c:ell(9, 9, 2, 2, C"2e5a2e"); c:px(8, 7, P.w_l); c:px(7, 8, P.w_l)
  c:hl(3, 15, 4, P.scr); c:px(5, 3, P.scr); c:px(9, 2, P.scr); c:px(13, 3, P.scr)       -- lashes
  c:selout()
  for _, s in ipairs({ { 16, 2 }, { 2, 15 } }) do c:px(s[1], s[2], GOLD_L) end
  return c.img
end

local function upCharm()
  local c = canvas(18, 18)
  c:line(5, 0, 9, 4, GOLD_D); c:line(13, 0, 9, 4, GOLD_D)                                -- chain
  c:ell(9, 10.5, 6.5, 6.5, GOLD); c:ell(9, 10.5, 5, 5, C"2a2440")
  for _, d in ipairs({ { 7, 8 }, { 10, 8 }, { 7, 11 }, { 10, 11 } }) do c:rect(d[1], d[2], 2, 2, LEAF) end
  c:px(9, 10, LEAF_D)
  c:px(6, 6, GOLD_L); c:px(5, 7, GOLD_L)
  c:selout(C"6a4614")
  return c.img
end

-- ---------------------------------------------------------------- ending
-- Ticket paper, tiled: borders 8 px, the dashed edge repeats every 4 px so tiling keeps it even.
local function ticket()
  local img = Image(32, 32, ColorMode.RGB)
  img:clear(CLEAR)
  local paper, paperD, edge, dash = C"fff4d8", C"f0dfb6", C"c9a86a", C"e0485a"
  for y = 0, 31 do for x = 0, 31 do img:drawPixel(x, y, paper) end end
  for x = 0, 31 do img:drawPixel(x, 0, edge); img:drawPixel(x, 31, edge); img:drawPixel(x, 30, paperD) end
  for y = 0, 31 do img:drawPixel(0, y, edge); img:drawPixel(31, y, edge) end
  for i = 0, 31 do
    if i % 4 < 2 then
      if i >= 4 and i <= 27 then img:drawPixel(i, 4, dash); img:drawPixel(i, 27, dash) end
      if i >= 4 and i <= 27 then img:drawPixel(4, i, dash); img:drawPixel(27, i, dash) end
    end
  end
  for _, p in ipairs({ { 0, 0 }, { 31, 0 }, { 0, 31 }, { 31, 31 } }) do img:drawPixel(p[1], p[2], CLEAR) end
  return img
end

local function ball()
  local c = canvas(26, 26)
  c:ell(13, 13, 12.5, 12.5, C"2a2440")
  c:ell(13, 13, 12.5, 12.5, GOLD, function(x, y) return (x - 13) ^ 2 + (y - 13) ^ 2 > 10.8 ^ 2 end)
  c:ell(13, 13, 10.5, 10.5, C"3a3358", function(x, y) return x + y < 22 end)
  c:ell(8, 7, 2.5, 1.6, C"6a6290")
  c:selout(C"1a1626")
  return c.img
end

local function stamp()
  local c = canvas(34, 34, 0)
  local red = C("d8333f", 235)
  c:shape(function(x, y) local d = math.sqrt((x - 17) ^ 2 + (y - 17) ^ 2); return (d <= 16.5 and d >= 14.5) or (d <= 12.5 and d >= 11.5) end, red)
  for i = 0, 7 do
    local a = i / 8 * math.pi * 2
    c:px(math.floor(17 + math.cos(a) * 13.6), math.floor(17 + math.sin(a) * 13.6), red)
  end
  return c.img
end

-- ---------------------------------------------------------------- title characters (composited)
local function loadImage(rel)
  local spr = app.open(artDir .. "/" .. rel)
  if not spr then return nil end
  local img = Image(spr.width, spr.height, ColorMode.RGB)
  img:drawSprite(spr, 1)
  spr:close()
  return img
end

local function stack(parts)
  local w, h = 0, 0
  for _, p in ipairs(parts) do if p then w = math.max(w, p.width); h = math.max(h, p.height) end end
  local img = Image(w, h, ColorMode.RGB)
  img:clear(CLEAR)
  return img, w, h
end

local function titleHero()
  local base, l, r, face = loadImage("Protagonist/Hero_Base.aseprite"), loadImage("Protagonist/Hero_ArmL.aseprite"),
    loadImage("Protagonist/Hero_ArmR.aseprite"), loadImage("Protagonist/Hero_Face_Happy.aseprite")
  local img = stack({ base })
  img:drawImage(base, Point(0, 0)); img:drawImage(l, Point(0, 0)); img:drawImage(r, Point(0, 0))
  -- face canvas (24 x 10) centre sits 2 px above the base canvas centre
  img:drawImage(face, Point(img.width // 2 - face.width // 2, img.height // 2 - 2 - face.height // 2))
  return img
end

-- Body + face only: the translucent halo would flatten against the empty canvas into a dark square.
local function titleFairy()
  local body, face = loadImage("Fairy/Fairy_Up.aseprite"), loadImage("Fairy/Fairy_Face_Happy.aseprite")
  local img = stack({ body, face })
  local function centre(p) img:drawImage(p, Point((img.width - p.width) // 2, (img.height - p.height) // 2)) end
  centre(body); centre(face)
  return img
end

-- ---------------------------------------------------------------- build
add("UI_Icon_Morning", iconMorning())
add("UI_Icon_Commute", iconCommute())
add("UI_Icon_Daytime", iconDaytime())
add("UI_Icon_Luck", iconLuck())
add("UI_BarFill", barFill())
add("UI_Up_BigHand", upBigHand())
add("UI_Up_Wings", upWings())
add("UI_Up_Eye", upEye())
add("UI_Up_Charm", upCharm())
add("UI_Ticket", ticket())
add("UI_Ball", ball())
add("UI_Stamp", stamp())
add("UI_Title_Hero", titleHero())
add("UI_Title_Fairy", titleFairy())

for _, name in ipairs(order) do art[name]:saveAs(outDir .. "/" .. name .. ".png") end
print("saved " .. #order .. " UI images to " .. outDir)

if previewDir then
  local sheet = Image(330, 60, ColorMode.RGB)
  sheet:clear(C"332d47")
  local x = 4
  for _, name in ipairs(order) do
    local img = art[name]
    sheet:drawImage(img, Point(x, (60 - img.height) // 2))
    x = x + img.width + 4
  end
  lib.scaled(sheet, 4):saveAs(previewDir .. "/ui_art_sheet.png")
end
