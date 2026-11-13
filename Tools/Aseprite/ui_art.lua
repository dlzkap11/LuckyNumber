-- UI illustrations that sit on top of the frames drawn by ui.lua (PNG, imported at 16 PPU by
-- Assets/Editor/UiArtImporter.cs). Same house pixel style as the world art.
--
--   UI_Icon_Morning / _Commute / _Daytime   time-slot icons for the HUD chip
--   UI_Icon_Luck                            a gold horseshoe next to the luck meter
--   UI_BarFill                              the luck meter fill (greys, tinted by code; 9-slice)
--   UI_Up_BigHand / _Wings / _Eye / _Charm  Fairy's Rest upgrade icons
--   UI_Up_Pouch / _Streak / _Horseshoe / _Palm
--   UI_Ticket                               the lottery ticket on the ending (numbers and stamp drawn by code)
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
  -- gold sparkles in the free bottom corners (same accent as the other upgrade icons)
  for _, s in ipairs({ { 1, 16 }, { 16, 16 } }) do c:px(s[1], s[2], GOLD_L) end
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

-- Four-leaf clover of 2 x 2 leaves around (cx, cy), as on the Clover Charm.
local function clover(c, cx, cy, leaf, heart)
  for _, d in ipairs({ { -2, -2 }, { 1, -2 }, { -2, 1 }, { 1, 1 } }) do c:rect(cx + d[1], cy + d[2], 2, 2, leaf) end
  c:px(cx, cy, heart)
end

-- Clover Pouch: a drawstring pouch with a clover on it.
local function upPouch()
  local c = canvas(18, 18)
  local cloth, clothL, clothD = C"d2a46a", C"ecc994", C"a87a45"
  c:ell(9, 12, 6.5, 5, cloth)                                   -- body
  c:rect(6, 5, 6, 3, cloth)                                     -- neck
  c:ell(9, 3.5, 4.5, 2, clothL)                                 -- gathered top
  c:shape(function(x, y) return c:opaque(x, y) and y > 6 and (not c:opaque(x + 1, y) or not c:opaque(x, y + 1)) end, clothD)
  c:shape(function(x, y) return c:opaque(x, y) and y > 7 and (not c:opaque(x - 1, y) or not c:opaque(x, y - 1)) end, clothL)
  c:hl(6, 11, 6, GOLD_D); c:px(12, 7, GOLD_D); c:px(13, 8, GOLD)  -- drawstring and tassel
  clover(c, 9, 12, LEAF, LEAF_D)
  c:selout(C"5a3d2e")
  for _, s in ipairs({ { 1, 1 }, { 16, 2 } }) do c:px(s[1], s[2], GOLD_L) end
  return c.img
end

-- Lucky Streak: three clovers climbing to the top right, brighter each step.
local function upStreak()
  local c = canvas(18, 18)
  clover(c, 3, 14, LEAF_D, C"2e5a2e")
  clover(c, 9, 9, LEAF, LEAF_D)
  clover(c, 15, 4, LEAF_L, LEAF)
  c:px(6, 11, GOLD_L); c:px(12, 6, GOLD_L)                      -- the trail between them
  c:selout(C"2e5a2e")
  for _, s in ipairs({ { 1, 1 }, { 16, 16 } }) do c:px(s[1], s[2], GOLD_L) end
  return c.img
end

-- Horseshoe: an iron horseshoe (the gold one is the luck meter's icon), with a lucky sparkle in its cup.
local function upHorseshoe()
  local c = canvas(18, 18)
  local function inShoe(x, y)
    local d = math.sqrt((x - 9) ^ 2 + (y - 9) ^ 2)
    if y >= 9 then return d <= 8 and d >= 4.5 end
    return y >= 1 and ((x >= 1 and x <= 5) or (x >= 13 and x <= 17))
  end
  c:shape(inShoe, P.iron)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x + 1, y) or not inShoe(x, y + 1)) end, P.iron_d)
  c:shape(function(x, y) return inShoe(x, y) and (not inShoe(x - 1, y) or not inShoe(x, y - 1)) end, P.iron_l)
  for _, h in ipairs({ { 2, 3 }, { 2, 6 }, { 15, 3 }, { 15, 6 }, { 3, 12 }, { 14, 12 } }) do c:px(h[1], h[2], P.iron_d) end
  c:sparkle(9, 5)
  c:selout(C"2a2d38")
  return c.img
end

-- Steady Palm: the fairy's open hand (as on Big Hand, smaller) already held up in front of a red jinx.
local function upPalm()
  local c = canvas(18, 18)
  local function capsule(x, y, ax, ay, bx, by, r)
    local vx, vy = bx - ax, by - ay
    local t = math.max(0, math.min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy)))
    local dx, dy = ax + vx * t - x, ay + vy * t - y
    return dx * dx + dy * dy <= r * r
  end
  local function inHand(x, y)
    if ((x - 9.5) / 4.6) ^ 2 + ((y - 13) / 3.6) ^ 2 <= 1 then return true end
    for i, fx in ipairs({ 6.5, 8.8, 11.1, 13.3 }) do
      if capsule(x, y, fx, ({ 6.5, 5, 5.5, 7.5 })[i], fx, 12, 1.15) then return true end
    end
    return capsule(x, y, 3.5, 11, 5.5, 14, 1.15)                -- thumb
  end
  -- the jinx box behind the hand, lit from the top
  local function inBox(x, y) return x >= 1 and x <= 16 and y >= 2 and y <= 12 and not inHand(x, y) end
  c:shape(inBox, P.r)
  c:shape(function(x, y) return inBox(x, y) and (y < 3 or x < 2) end, P.r_l)
  c:shape(function(x, y) return inBox(x, y) and (y >= 12 or x >= 16) end, P.r_d)
  c:shape(inHand, C"e8ffc6")
  c:shape(function(x, y) return inHand(x, y) and (not inHand(x + 1, y) or not inHand(x, y + 1)) end, C"b6ec84")
  c:selout()
  for _, s in ipairs({ { 0, 0 }, { 17, 0 } }) do c:px(s[1], s[2], GOLD_L) end
  return c.img
end

-- ---------------------------------------------------------------- ending
-- The lottery ticket, one 128 x 48 illustration shown at 6 canvas units per pixel. Layout (image px),
-- mirrored in GameUI.ShowEnding:
--   stub with a clover crest and a barcode, a perforation at x 24
--   green header band (centre 75.5, 7) for the "TONIGHT'S LUCKY NUMBERS" text
--   three number cells centred at x 40.5 / 64.5 / 88.5, y 28 (digits are drawn by code)
--   a dashed stamp circle centred at (113, 28) where the grade stamp lands
local function ticket()
  local c = canvas(126, 46)
  local paper, paperD, paperL = C"fff4d8", C"efdcae", C"fffbee"
  local band, bandD, gold, red = C"3f9a5e", C"2f7a48", GOLD, C"e0485a"
  -- paper with soft corners and a faint clover watermark
  c:rect(0, 0, 126, 46, paper); c:round(0, 0, 126, 46)
  c:hl(1, 124, 45, paperD); c:vl(125, 1, 44, paperD); c:hl(1, 124, 0, paperL)
  for y = 16, 42, 9 do for x = 30 + (y % 2) * 5, 98, 10 do c:px(x, y, mix(paper, LEAF, 0.12)) end end
  -- perforation between the stub and the ticket, with half-moon notches
  for y = 2, 43, 3 do c:px(23, y, paperD) end
  c:ell(23.5, -0.5, 2, 2, CLEAR); c:ell(23.5, 46.5, 2, 2, CLEAR)
  -- stub: a clover crest in a gold ring, and a barcode
  c:ell(11, 13, 7, 7, gold); c:ell(11, 13, 5.8, 5.8, paperL)
  for _, d in ipairs({ { 8, 10 }, { 11, 10 }, { 8, 13 }, { 11, 13 } }) do c:rect(d[1], d[2], 2, 2, LEAF) end
  c:px(10, 12, LEAF_D); c:px(12, 15, LEAF_D); c:px(13, 16, LEAF_D)
  local bars = { 1, 2, 1, 1, 3, 1, 2, 1, 1, 2 }
  local x = 3
  for i, w in ipairs(bars) do
    if i % 2 == 1 then c:rect(x, 26, w, 14, P.scr) end
    x = x + w
  end
  -- header band with a gold edge
  c:rect(26, 2, 98, 9, band); c:hl(26, 123, 2, mix(band, P.w_l, 0.3)); c:hl(26, 123, 10, bandD)
  c:hl(26, 123, 11, gold)
  -- three number cells
  for _, x0 in ipairs({ 29, 53, 77 }) do
    c:rect(x0, 15, 22, 25, gold)
    c:rect(x0 + 1, 16, 20, 23, C"ffffff")
    c:hl(x0 + 1, x0 + 20, 16, C"e8e2d0"); c:vl(x0 + 1, 16, 38, C"e8e2d0")
    c:hl(x0, x0 + 21, 40, paperD)
  end
  -- dashed circle where the grade stamp lands
  c:shape(function(px, py)
    local d = math.sqrt((px - 112.5) ^ 2 + (py - 27.5) ^ 2)
    local a = math.atan(py - 27.5, px - 112.5)
    return d <= 10.5 and d >= 9.5 and math.floor((a + math.pi) / (math.pi / 10)) % 2 == 0
  end, mix(red, paper, 0.45))
  c:selout(C"6a4614")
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
add("UI_Up_Pouch", upPouch())
add("UI_Up_Streak", upStreak())
add("UI_Up_Horseshoe", upHorseshoe())
add("UI_Up_Palm", upPalm())
add("UI_Ticket", ticket())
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
