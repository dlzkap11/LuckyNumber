-- UI art: 9-slice frames for panels, buttons, HUD/hint chips and the luck bar.
-- Saved as PNG (not .aseprite) because the 9-slice borders live in the texture importer
-- (Assets/Editor/UiArtImporter.cs sets them by file name, at 16 PPU like the rest of the art).
--
-- Buttons and chips are drawn in greys so the UI can tint them (Image.color / SpriteRenderer.color):
-- white becomes the tint, the shade becomes a darker tint, and the dark outline stays dark.
-- The card is drawn in full colour and used untinted.
--
-- Usage:
--   Aseprite.exe -b --script-param out=<Assets/Art/UI> [--script-param preview=<dir>] --script ui.lua

local outDir = app.params["out"]
local previewDir = app.params["preview"]
assert(outDir, "missing --script-param out=<dir>")

local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))
local C, P, CLEAR = lib.C, lib.P, lib.CLEAR

local OUT = P.out

-- Rounded rectangle outline ring `inset` px in from the edge. `top` colours the top and left side,
-- `bottom` the bottom and right side, so rings read as lit from the top-left.
local function ring(img, inset, top, bottom)
  local w, h = img.width, img.height
  local x0, y0, x1, y1 = inset, inset, w - 1 - inset, h - 1 - inset
  for x = x0, x1 do img:drawPixel(x, y0, top); img:drawPixel(x, y1, bottom) end
  for y = y0, y1 do img:drawPixel(x0, y, top); img:drawPixel(x1, y, bottom) end
  img:drawPixel(x1, y0, bottom)
  img:drawPixel(x0, y1, bottom)
end

local function fill(img, inset, col, insetBottom)
  for y = inset, img.height - 1 - (insetBottom or inset) do
    for x = inset, img.width - 1 - inset do img:drawPixel(x, y, col) end
  end
end

-- Cuts the outer corners into a 1-px diagonal so every frame reads round, not boxy.
local function roundCorners(img)
  local w, h = img.width, img.height
  for _, p in ipairs({ { 0, 0, 1, 1 }, { w - 1, 0, -1, 1 }, { 0, h - 1, 1, -1 }, { w - 1, h - 1, -1, -1 } }) do
    local x, y, dx, dy = p[1], p[2], p[3], p[4]
    img:drawPixel(x, y, CLEAR)
    img:drawPixel(x + dx, y, CLEAR)
    img:drawPixel(x, y + dy, CLEAR)
    img:drawPixel(x + dx, y + dy, OUT)
  end
end

local art, order = {}, {}
local function add(name, img) art[name] = img; order[#order + 1] = name end

-- ---------------------------------------------------------------- card (title, shop, ending)
-- Dark storybook card with a gold frame: outline, 2 px gold rim, dark keyline, plum fill.
do
  local img = Image(24, 24, ColorMode.RGB)
  img:clear(CLEAR)
  local fillCol, fillTop = C"332d47", C"3e3757"
  fill(img, 0, OUT)
  ring(img, 1, P.g_l, P.g_d)
  ring(img, 2, P.g, P.g)
  ring(img, 3, OUT, OUT)
  fill(img, 4, fillCol)
  for x = 4, img.width - 5 do img:drawPixel(x, 4, fillTop) end
  roundCorners(img)
  -- Little gold studs in the rim corners.
  for _, p in ipairs({ { 2, 2 }, { 21, 2 }, { 2, 21 }, { 21, 21 } }) do img:drawPixel(p[1], p[2], P.sun_l) end
  add("UI_Card", img)
end

-- ---------------------------------------------------------------- button (tinted)
-- Raised key: outline, white face with a bright top lip, 2 px shade along the bottom.
do
  local img = Image(16, 18, ColorMode.RGB)
  img:clear(CLEAR)
  fill(img, 0, OUT)
  fill(img, 1, P.w_l, 1)
  for x = 1, img.width - 2 do
    img:drawPixel(x, img.height - 2, P.m)
    img:drawPixel(x, img.height - 3, P.w_d)
  end
  for x = 2, img.width - 3 do img:drawPixel(x, 1, C"ffffff") end
  img:drawPixel(1, 1, P.w_l)
  roundCorners(img)
  add("UI_Button", img)
end

-- ---------------------------------------------------------------- chip (tinted)
-- Small label plate for the HUD and the hints floating over jinxes.
do
  local img = Image(10, 10, ColorMode.RGB)
  img:clear(CLEAR)
  fill(img, 0, OUT)
  fill(img, 1, P.w_l)
  for x = 1, img.width - 2 do img:drawPixel(x, img.height - 2, P.w_d) end
  roundCorners(img)
  add("UI_Chip", img)
end

-- ---------------------------------------------------------------- bar (luck meter frame)
-- Recessed groove; the fill is a plain tinted rectangle laid inside it in code.
do
  local img = Image(10, 8, ColorMode.RGB)
  img:clear(CLEAR)
  fill(img, 0, OUT)
  fill(img, 1, P.scr_d)
  for x = 1, img.width - 2 do img:drawPixel(x, 1, C"14161f") end
  roundCorners(img)
  add("UI_Bar", img)
end

for _, name in ipairs(order) do
  local img = art[name]
  img:saveAs(outDir .. "/" .. name .. ".png")
  if previewDir then lib.scaled(img, 12):saveAs(previewDir .. "/" .. name .. ".png") end
  print("saved " .. name)
end
