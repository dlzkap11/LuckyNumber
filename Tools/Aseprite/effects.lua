-- Effects in the house pixel style (16 px per unit). White sprites are tinted by code.
--
--   Fx_Sparkle / Fx_Sparkle_Twinkle   the clickable luck fragment, a gold four-point star in two frames
--   Fx_Plus                           a tiny white cross sparkle: burst particles and the fairy's tail
--   Fx_Ring                           a white 2 px ring, scaled up for the block / lucky flash
--
-- Usage:
--   Aseprite.exe -b --script-param out=<dir> [--script-param preview=<dir>] --script effects.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local C, P, canvas = lib.C, lib.P, lib.canvas

local GOLD, GOLD_D, GOLD_L, WHITE = C"ffd84a", C"e0a52c", C"fff2a6", C"ffffff"

-- A four-point star: long thin rays plus a round core.
local function star(size, rays)
  local c = canvas(size, size)
  local m = (size - 1) / 2
  c:shape(function(x, y)
    local dx, dy = math.abs(x - m - 0.5), math.abs(y - m - 0.5)
    return (dx <= 0.6 and dy <= rays) or (dy <= 0.6 and dx <= rays) or (dx + dy <= rays * 0.45)
  end, GOLD)
  c:shape(function(x, y)
    local dx, dy = x - m - 0.5, y - m - 0.5
    return c:opaque(x, y) and (dx > 0.3 or dy > 0.3) and math.abs(dx) + math.abs(dy) > rays * 0.3
  end, GOLD_D)
  c:ell(m + 0.5, m + 0.5, rays * 0.28, rays * 0.28, GOLD_L)
  c:px(math.floor(m), math.floor(m), WHITE)
  c:selout(C"7a4e1a")
  return c
end

local function plus()
  local c = canvas(5, 5, 0)
  c:rect(2, 0, 1, 5, WHITE); c:rect(0, 2, 5, 1, WHITE); c:rect(1, 1, 3, 3, WHITE)
  return c
end

local function ring()
  local c = canvas(32, 32, 0)
  c:shape(function(x, y)
    local d = math.sqrt((x - 16) ^ 2 + (y - 16) ^ 2)
    return d <= 15.5 and d >= 13.5
  end, WHITE)
  return c
end

local art, order = {}, {}
local function add(name, c) art[name] = c; order[#order + 1] = name end
add("Fx_Sparkle", star(15, 7))
add("Fx_Sparkle_Twinkle", star(15, 5))
add("Fx_Plus", plus())
add("Fx_Ring", ring())
for _, name in ipairs(order) do lib.save(art[name], outDir, name) end
print("saved " .. #order .. " sprites to " .. outDir)

if previewDir then
  local sheet = Image(110, 40, ColorMode.RGB)
  sheet:clear(C"8f8a99")
  local x = 4
  for _, name in ipairs(order) do
    local img = art[name].img
    sheet:drawImage(img, Point(x, (40 - img.height) // 2))
    x = x + img.width + 6
  end
  lib.scaled(sheet, 6):saveAs(previewDir .. "/effects_sheet.png")
end
