-- Shared pixel-art helpers for the generator scripts (morning.lua, protagonist.lua).
-- Load with: local lib = dofile(app.fs.joinPath(app.fs.filePath(debug.getinfo(1, "S").source:sub(2)), "pixel_lib.lua"))

local pc = app.pixelColor
local rgba = pc.rgba
local CLEAR = rgba(0, 0, 0, 0)

local function C(hex, a)
  return rgba(tonumber(hex:sub(1, 2), 16), tonumber(hex:sub(3, 4), 16), tonumber(hex:sub(5, 6), 16), a or 255)
end

local function mix(a, b, t)
  return rgba(
    math.floor(pc.rgbaR(a) + (pc.rgbaR(b) - pc.rgbaR(a)) * t + 0.5),
    math.floor(pc.rgbaG(a) + (pc.rgbaG(b) - pc.rgbaG(a)) * t + 0.5),
    math.floor(pc.rgbaB(a) + (pc.rgbaB(b) - pc.rgbaB(a)) * t + 0.5),
    255)
end

-- ---------------------------------------------------------------- palette
local P = {
  out    = C"2b2433",
  wood_d = C"6b4429", wood = C"9a6a43", wood_l = C"c08a5a", wood_hl = C"dcae7c",
  w_d    = C"b4b8c6", w = C"e4e7ee", w_l = C"fbfcfd",
  sky_d  = C"8fc0e8", sky = C"b8dcf5", sky_l = C"e3f3ff",
  sun_d  = C"ffc65a", sun = C"ffe08a", sun_l = C"fff4cf",
  b_d    = C"4f5f9e", b = C"6f82c4", b_l = C"97a8e0",
  r_d    = C"8e2a3a", r = C"c8414f", r_l = C"e8707a",
  p_d    = C"c96b74", p = C"f09ea1", p_l = C"ffc9c6",
  m_d    = C"6e7380", m = C"a3a8b5", m_l = C"d4d8e0",
  g_d    = C"9a7424", g = C"d9a93a", g_l = C"f4d473",
  scr_d  = C"1c1f2b", scr = C"2e3447", scr_l = C"4a5270",
  brown_d = C"3b271e", brown = C"5a3d2e", brown_l = C"7d5843",
  coffee = C"5a3520", foam = C"d9b48a", foam_l = C"f2dcb8",
  iron_d = C"4e525d", iron = C"7f8492", iron_l = C"b8bcc7",
  green = C"6cc46f", yellow = C"f6e27a", note = C"fff7c2",
  ceramic_d = C"3f6f86", ceramic = C"5b93ab", ceramic_l = C"86b9cd",
  -- Read-at-a-glance cue shared by look-alike pairs (6:44 / 7:07, $6.66 / $7.77 ...):
  -- a jinx shows its number in red, a lucky sign in green with a gold sparkle (Cv:sparkle).
  jinx = C"ff5a5a", luck = C"6fe08a",
}

-- ---------------------------------------------------------------- canvas
-- Coordinates passed to the drawing methods are content coordinates; `m` px of margin are added around
-- the content so `outline` has room to draw.
local Cv = {}
Cv.__index = Cv

local function canvas(w, h, margin)
  margin = margin == nil and 1 or margin
  local c = setmetatable({ w = w, h = h, m = margin, iw = w + margin * 2, ih = h + margin * 2 }, Cv)
  c.img = Image(c.iw, c.ih, ColorMode.RGB)
  c.img:clear(CLEAR)
  return c
end

function Cv:px(x, y, col)
  x, y = math.floor(x) + self.m, math.floor(y) + self.m
  if self.clip then
    local k = self.clip
    if x - self.m < k[1] or y - self.m < k[2] or x - self.m >= k[1] + k[3] or y - self.m >= k[2] + k[4] then return end
  end
  if x >= 0 and y >= 0 and x < self.iw and y < self.ih then self.img:drawPixel(x, y, col) end
end

function Cv:get(x, y)
  x, y = math.floor(x) + self.m, math.floor(y) + self.m
  if x < 0 or y < 0 or x >= self.iw or y >= self.ih then return CLEAR end
  return self.img:getPixel(x, y)
end

function Cv:opaque(x, y) return pc.rgbaA(self:get(x, y)) > 0 end

function Cv:rect(x, y, w, h, col)
  for yy = y, y + h - 1 do for xx = x, x + w - 1 do self:px(xx, yy, col) end end
end

function Cv:hl(x0, x1, y, col) for x = x0, x1 do self:px(x, y, col) end end
function Cv:vl(x, y0, y1, col) for y = y0, y1 do self:px(x, y, col) end end

-- Filled box, lit from the top-left.
function Cv:bevel(x, y, w, h, base, light, dark)
  self:rect(x, y, w, h, base)
  if light then self:hl(x, x + w - 1, y, light); self:vl(x, y, y + h - 1, light) end
  if dark then self:hl(x, x + w - 1, y + h - 1, dark); self:vl(x + w - 1, y, y + h - 1, dark) end
end

-- Recessed panel: shadow top-left, light bottom-right.
function Cv:inset(x, y, w, h, base, light, dark)
  self:rect(x, y, w, h, base)
  self:hl(x, x + w - 1, y, dark); self:vl(x, y, y + h - 1, dark)
  self:hl(x + 1, x + w - 1, y + h - 1, light); self:vl(x + w - 1, y + 1, y + h - 1, light)
end

function Cv:round(x, y, w, h)
  self:px(x, y, CLEAR); self:px(x + w - 1, y, CLEAR)
  self:px(x, y + h - 1, CLEAR); self:px(x + w - 1, y + h - 1, CLEAR)
end

function Cv:shape(test, col, x0, y0, x1, y1)
  for y = y0 or 0, y1 or self.h - 1 do
    for x = x0 or 0, x1 or self.w - 1 do
      if test(x + 0.5, y + 0.5) then self:px(x, y, col) end
    end
  end
end

function Cv:ell(cx, cy, rx, ry, col, cond)
  self:shape(function(x, y)
    local dx, dy = (x - cx) / rx, (y - cy) / ry
    return dx * dx + dy * dy <= 1 and (not cond or cond(x, y))
  end, col, math.floor(cx - rx - 1), math.floor(cy - ry - 1), math.ceil(cx + rx + 1), math.ceil(cy + ry + 1))
end

function Cv:line(x0, y0, x1, y1, col)
  local dx, dy = math.abs(x1 - x0), -math.abs(y1 - y0)
  local sx, sy = x0 < x1 and 1 or -1, y0 < y1 and 1 or -1
  local err = dx + dy
  while true do
    self:px(x0, y0, col)
    if x0 == x1 and y0 == y1 then break end
    local e2 = 2 * err
    if e2 >= dy then err = err + dy; x0 = x0 + sx end
    if e2 <= dx then err = err + dx; y0 = y0 + sy end
  end
end

-- Thick segment from (ax, ay) to (bx, by) with radius r; `fn(t, side)` may pick the colour along it.
function Cv:capsule(ax, ay, bx, by, r, col)
  local vx, vy = bx - ax, by - ay
  local len2 = vx * vx + vy * vy
  self:shape(function(x, y)
    local t = math.max(0, math.min(1, ((x - ax) * vx + (y - ay) * vy) / len2))
    local px, py = ax + vx * t - x, ay + vy * t - y
    return px * px + py * py <= r * r
  end, col)
end

function Cv:outline(col)
  local snap = Image(self.img)
  local function a(x, y)
    if x < 0 or y < 0 or x >= self.iw or y >= self.ih then return 0 end
    return pc.rgbaA(snap:getPixel(x, y))
  end
  for y = 0, self.ih - 1 do
    for x = 0, self.iw - 1 do
      if a(x, y) == 0 and (a(x - 1, y) > 0 or a(x + 1, y) > 0 or a(x, y - 1) > 0 or a(x, y + 1) > 0) then
        self.img:drawPixel(x, y, col)
      end
    end
  end
end

-- Selective outline ("selout"), the house style for everything in front of the walls: each outline pixel
-- is a dark tone of the colour it touches, darkest underneath, so shapes read soft instead of inked.
local SELOUT_INK = C"2a1a28"
function Cv:selout(ink)
  ink = ink or SELOUT_INK
  local snap = Image(self.img)
  local function at(x, y)
    if x < 0 or y < 0 or x >= self.iw or y >= self.ih then return CLEAR end
    return snap:getPixel(x, y)
  end
  for y = 0, self.ih - 1 do
    for x = 0, self.iw - 1 do
      if pc.rgbaA(at(x, y)) == 0 then
        local below, above, right, left = at(x, y + 1), at(x, y - 1), at(x + 1, y), at(x - 1, y)
        local src, t
        if pc.rgbaA(below) > 0 then src, t = below, 0.6
        elseif pc.rgbaA(right) > 0 then src, t = right, 0.7
        elseif pc.rgbaA(left) > 0 then src, t = left, 0.72
        elseif pc.rgbaA(above) > 0 then src, t = above, 0.8 end
        if src then self.img:drawPixel(x, y, mix(src, ink, t)) end
      end
    end
  end
end

-- Small four-point gold sparkle centred on (x, y): the mark of a lucky sign. Draw it before selout.
function Cv:sparkle(x, y)
  self:px(x, y - 2, P.sun); self:px(x, y + 2, P.sun); self:px(x - 2, y, P.sun); self:px(x + 2, y, P.sun)
  self:px(x, y - 1, P.sun_l); self:px(x, y + 1, P.sun_l); self:px(x - 1, y, P.sun_l); self:px(x + 1, y, P.sun_l)
  self:px(x, y, P.w_l)
end

-- ---------------------------------------------------------------- pixel font (3x5)
local FONT = {
  ["0"] = { "111", "101", "101", "101", "111" },
  ["1"] = { "010", "110", "010", "010", "111" },
  ["2"] = { "111", "001", "111", "100", "111" },
  ["3"] = { "111", "001", "111", "001", "111" },
  ["4"] = { "101", "101", "111", "001", "001" },
  ["5"] = { "111", "100", "111", "001", "111" },
  ["6"] = { "111", "100", "111", "101", "111" },
  ["7"] = { "111", "001", "001", "010", "010" },
  ["8"] = { "111", "101", "111", "101", "111" },
  ["9"] = { "111", "101", "111", "001", "111" },
  [":"] = { "0", "1", "0", "1", "0" },
  ["F"] = { "111", "100", "110", "100", "100" },
  ["R"] = { "110", "101", "110", "101", "101" },
  ["I"] = { "111", "010", "010", "010", "111" },
  ["O"] = { "111", "101", "101", "101", "111" },
  ["C"] = { "111", "100", "100", "100", "111" },
  ["E"] = { "111", "100", "110", "100", "111" },
  ["."] = { "0", "0", "0", "0", "1" },
}

local function textWidth(s, scale, gap)
  scale, gap = scale or 1, gap or 1
  local w = 0
  for i = 1, #s do w = w + #FONT[s:sub(i, i)][1] * scale + (i < #s and gap or 0) end
  return w
end

function Cv:text(x, y, s, col, scale, gap)
  scale, gap = scale or 1, gap or 1
  for i = 1, #s do
    local g = FONT[s:sub(i, i)]
    for row = 1, #g do
      for colI = 1, #g[row] do
        if g[row]:sub(colI, colI) == "1" then
          self:rect(x + (colI - 1) * scale, y + (row - 1) * scale, scale, scale, col)
        end
      end
    end
    x = x + #g[1] * scale + gap
  end
end


-- Saves a canvas as a one-layer .aseprite file named after the sprite.
local function save(c, dir, name)
  local spr = Sprite(c.iw, c.ih, ColorMode.RGB)
  spr.layers[1].name = name
  local cel = spr.layers[1]:cel(1)
  if cel then cel.image = c.img else spr:newCel(spr.layers[1], 1, c.img, Point(0, 0)) end
  spr:saveAs(dir .. "/" .. name .. ".aseprite")
  spr:close()
end

local function scaled(img, s)
  local big = Image(img)
  big:resize(img.width * s, img.height * s)
  return big
end

return {
  pc = pc, rgba = rgba, CLEAR = CLEAR, C = C, mix = mix, P = P,
  canvas = canvas, textWidth = textWidth, save = save, scaled = scaled,
}
