FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_shovel：皮带铲刚体（骨架 §2.4 的 T07，左右各一，Left side 选侧）= 根部块（内装 Ø50 主带滚筒）+ 两根楔形侧梁
//   + 托板 + 三条 PU 带（两道缝）+ Ø12 鼻辊 + UHMW 底滑板 + 两侧 45° 导入侧裙 + 远心侧 MGN15 导轨
//   + J12 铲侧铰耳 ×2 + J15 拖车同步带电机（根部块外侧）+ 同步带 / 带轮（10-17，走远心侧梁槽道）。B2_运动副 J12–J15。
// 10-16 细化：侧梁前端加高成鼻辊轴座 + Ø6 鼻辊轴；导轨后端 / 前端橡胶缓冲块、后端限位开关（导轨前端截短 8 mm 让位）；
//   J15 电机 + 支架板（原占位块取消）；根部块顶棱、侧梁前端竖棱倒圆。
// 坐标同 B2_骨架 §0；FS 里单位 mm。零位：四杆上位，名义铲底 = zsh，铲水平。远心侧 = 外侧（右件 +X）。
// 底滑板可向下加厚作装配试调；按等待位里的实测间隙设值，并复核第 1 层及翻折姿态的净空。
// 侧视为楔形：带面从根部滚筒顶斜降到鼻辊顶（名义铲底 + 约 sh_lip），所以 Ø50 滚筒不必伸到铲底以下。
// 与 T06 铲根座的临时约定：根部块后面在 j04_moving_y + 14（止推面 +13 之后留 1 mm）；J12 两侧按同一铰心建模，
//   铲侧铰耳夹在铲根座两只铰耳之内（各留 1 mm），铰销属于铲根座。正式值整合时再定。
// 连接器 J12、J15 为临时坐标（骨架 §2.2），整合时只改坐标不改名。
// 不属于本刚体：铲根座（含铰销、锁销）、吸盘拖车、摆臂、吸盘。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS stow_x sh_y0 sh_L sh_w sh_root_h sh_lip zsh pin_d sh_t pad_z lip_gap
const P_stow_x = 250;   // stow_x = 0.25 m
const P_sh_y0 = 905;   // sh_y0 = 0.905 m
const P_sh_L = 620;   // sh_L = 0.62 m
const P_sh_w = 460;   // sh_w = 0.46 m
const P_sh_root_h = 60;   // sh_root_h = 0.06 m
const P_sh_lip = 15;   // sh_lip = 0.015 m
const P_zsh = 170;   // zsh = 0.17 m
const P_pin_d = 12;   // pin_d = 0.012 m
const P_sh_t = 35;   // sh_t = 0.035 m
const P_pad_z = 130;   // pad_z = 0.13 m
const P_lip_gap = 10;   // lip_gap = 0.01 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const ROOT_Y0 = 14;     // 临时、非接口尺寸：根部块后面在 sh_y0 后面多少（铲根座止推面 +13，留 1 mm）
const ROOT_L = 60;      // 假设：根部块沿 Y 长
const DRUM_R = 25;      // Ø50 主带电动滚筒（B2_运动副 J14）
const NOSE_R = 6;       // Ø12 鼻辊
const SLIDE_T = 3;      // UHMW 底滑板厚
const BEAM_W = 20;      // 侧梁宽（6082 铝 20×35）
const TRAY_T = 3;       // 铝托板厚
const BELT_T = 1.5;     // PU 带厚
const SNUB_R = 2.5;     // 假设：回程带张紧小辊半径（Ø5，铲尖处托板和底滑板之间只有约 10 mm）
const SNUB_DY = 34;     // 假设：张紧小辊在鼻辊中心之后
const BELT_GAP = 7;     // 三条带之间的缝
const SKIRT = 12;       // 导入侧裙 45° 斜面宽 / 高
const RAIL_W = 10;      // MGN15 导轨侧装：伸出侧梁外的厚度
const RAIL_H = 15;      // MGN15 导轨宽（竖向）
const RAIL_Z0 = 18;     // 导轨底高出铲底（10-16 由 13 抬到 18：拖车滑块要包住导轨上下面，下沿让开导入侧裙）
const RG_D = 1.2;       // 导轨 V 形滚道深
const RG_W = 1.4;       // 导轨 V 形滚道半宽
const BLK_LIP_T = 5;    // 同 T10：拖车滑块包住导轨上下面的唇厚
const PH_HJ_X0 = 28;    // 临时、非接口尺寸：J12 铲侧铰耳内侧离中线（铲根座铰耳内侧在 40）
const PH_HJ_T = 11;     // 临时、非接口尺寸：J12 铲侧铰耳厚
const PH_HJ_Y = P_sh_y0 + 5;           // J12 铰心 y（D23：在铲根座竖板前面和铲根部块后面之间的缝里，= B2_drop yh）
const PH_HJ_Z = P_zsh + P_sh_root_h - 10;   // J12 铰心 z（D23：压到带面以下，铰耳顶 = 铰心 + 8 ≤ 带面）
const PH_HJ_PIN = P_pin_d / 2;   // J12 铰销半径（参数 pin_d，孔同径）
const LOCK_DY = -4;     // 同 B2_drop：竖直锁孔相对 J12 铰心的 y 偏移（铲翻到竖直后对上铲根座锁销）
const LOCK_DZ = -14;    // 同 B2_drop：竖直锁孔相对 J12 铰心的 z 偏移
const LOCK_R = 3;       // 同 B2_drop：锁销半径
const NOSE_AX = 3;      // 假设：鼻辊轴半径（Ø6）
const MOT_D = 28;       // 假设：J15 同步带电机外径（小型步进 / 无刷）
const MOT_L = 36;       // 假设：J15 电机机身长
// 10-17 J15 同步带（GT2，5 mm 宽）：走在远心侧梁里的槽道中，两只带轮轴沿 X；拖车后滑块伸出夹带片，从梁顶窄缝插下去夹住上带
const BT_RP = 6;        // 假设：GT2 带轮半径（20 齿约 Ø12）
const BT_T = 1.5;       // 假设：同步带厚
const BT_XI = 7.5;      // 带 / 带轮内侧离侧梁外面（带宽 5：外面 − 7.5 … − 2.5）
const BT_XO = 2.5;
const BT_ZC = 20;       // 带轮中心高出铲底（上带顶 = 铲底 + 27.5，梁顶 = 铲底 + 33）
const BT_YF = 25;       // 前带轮中心在铲尖之后
const SLOT_W = 4;       // 梁顶窄缝宽（夹带片厚 3）

// ---------------------------------------------------------------- 配色（全项目统一，不要改）
const C_FRAME = color(0.22, 0.36, 0.54, 1);         // 承力结构（蓝灰）
const C_BRACKET = color(0.25, 0.27, 0.30, 1);       // 支架、座、小件（深灰）
const C_ALU = color(0.80, 0.82, 0.84, 1);           // 运动件、铝型材（亮银）
const C_DRIVE = color(0.16, 0.17, 0.19, 1);         // 电机、链、驱动（近黑）
const C_RUBBER = color(0.10, 0.10, 0.10, 1);        // 履带、皮带、泡沫
const C_ACCENT = color(0.90, 0.72, 0.00, 1);        // 警示、强调（黄）
const C_SHELL = color(0.86, 0.87, 0.88, 1);         // 外壳、盖板（浅灰）
const C_BALLAST = color(0.45, 0.47, 0.50, 1);       // 铅配重
const C_PLACEHOLDER = color(0.95, 0.55, 0.20, 0.6); // 占位件（半透明橙）

// ================================================================ 辅助函数（不要改）

function v(x, y, z) returns Vector
{
    return vector(x, y, z) * MM;
}

// 草图平面。草图坐标：xyPlane = (x, y)，xzPlane = (x, z)，yzPlane = (y, z)
function xyPlane(z0) returns Plane
{
    return plane(v(0, 0, z0), vector(0, 0, 1), vector(1, 0, 0));
}

function xzPlane(y0) returns Plane
{
    return plane(v(0, y0, 0), vector(0, -1, 0), vector(1, 0, 0));
}

function yzPlane(x0) returns Plane
{
    return plane(v(x0, 0, 0), vector(1, 0, 0), vector(0, 1, 0));
}

// 多边形截面拉伸。pts = [[a, b], ...]（草图坐标，mm），dir = 拉伸方向，depth = 长度（mm）
function polyPrism(context is Context, id is Id, pl is Plane, pts is array, dir is Vector, depth) returns Query
{
    const sk = newSketchOnPlane(context, id + "sk", { "sketchPlane" : pl });
    var p2 = [];
    for (var p in pts)
    {
        p2 = append(p2, vector(p[0], p[1]) * MM);
    }
    skPolyline(sk, "p", { "points" : append(p2, p2[0]) });
    skSolve(sk);
    opExtrude(context, id + "ex", { "entities" : qSketchRegion(id + "sk"), "direction" : dir, "endBound" : BoundingType.BLIND, "endDepth" : depth * MM });
    opDeleteBodies(context, id + "del", { "entities" : qCreatedBy(id + "sk", EntityType.BODY) });
    return qCreatedBy(id + "ex", EntityType.BODY);
}

// 长方体：两个对角点（mm），顺序随意
function cuboid(context is Context, id is Id, c1 is Vector, c2 is Vector) returns Query
{
    fCuboid(context, id, { "corner1" : c1, "corner2" : c2 });
    return qCreatedBy(id, EntityType.BODY);
}

function boxMM(context is Context, id is Id, x0, x1, y0, y1, z0, z1) returns Query
{
    return cuboid(context, id, v(min(x0, x1), min(y0, y1), min(z0, z1)), v(max(x0, x1), max(y0, y1), max(z0, z1)));
}

// 圆柱：轴沿 x / y / z，两端坐标 a、b，其余两个坐标定轴线，r = 半径（mm）
function cylX(context is Context, id is Id, xa, xb, y, z, r) returns Query
{
    fCylinder(context, id, { "bottomCenter" : v(min(xa, xb), y, z), "topCenter" : v(max(xa, xb), y, z), "radius" : r * MM });
    return qCreatedBy(id, EntityType.BODY);
}

function cylY(context is Context, id is Id, x, ya, yb, z, r) returns Query
{
    fCylinder(context, id, { "bottomCenter" : v(x, min(ya, yb), z), "topCenter" : v(x, max(ya, yb), z), "radius" : r * MM });
    return qCreatedBy(id, EntityType.BODY);
}

function cylZ(context is Context, id is Id, x, y, za, zb, r) returns Query
{
    fCylinder(context, id, { "bottomCenter" : v(x, y, min(za, zb)), "topCenter" : v(x, y, max(za, zb)), "radius" : r * MM });
    return qCreatedBy(id, EntityType.BODY);
}

// 倒圆：给经过这些点的棱边倒圆。pts = [[x, y, z], ...] 取棱边中点（mm）。找不到棱边会报错
function filletAt(context is Context, id is Id, body is Query, pts is array, r)
{
    var qs = [];
    for (var p in pts)
    {
        qs = append(qs, qContainsPoint(qOwnedByBody(body, EntityType.EDGE), v(p[0], p[1], p[2])));
    }
    opFillet(context, id, { "entities" : qUnion(qs), "radius" : r * MM });
}

// 空心化：向内抽壳成封闭空壳，wall = 壁厚（mm）
function hollow(context is Context, id is Id, body is Query, wall)
{
    opShell(context, id, { "entities" : body, "thickness" : -wall * MM });
}

// 并集：要有面接触或重叠；只有棱边接触会报错；不相连的实体不会合成一个零件
function join(context is Context, id is Id, bodies is Query)
{
    opBoolean(context, id, { "tools" : bodies, "operationType" : BooleanOperationType.UNION });
}

// 差集：从 targets 里减去 tools，tools 用完自动删除
function cut(context is Context, id is Id, targets is Query, tools is Query)
{
    opBoolean(context, id, { "tools" : tools, "targets" : targets, "operationType" : BooleanOperationType.SUBTRACTION });
}

// 镜像到 −X 一侧（左右对称件：先造 +X 侧 _R，再镜像出 _L），返回新实体
function mirrorX(context is Context, id is Id, bodies is Query) returns Query
{
    opPattern(context, id, { "entities" : bodies, "transforms" : [mirrorAcross(plane(v(0, 0, 0), vector(1, 0, 0)))], "instanceNames" : ["m"] });
    return qCreatedBy(id, EntityType.BODY);
}

// 零件名（英文）+ 颜色
function paint(context is Context, bodies is Query, name is string, c is Color)
{
    setProperty(context, { "entities" : bodies, "propertyType" : PropertyType.NAME, "value" : name });
    setProperty(context, { "entities" : bodies, "propertyType" : PropertyType.APPEARANCE, "value" : c });
    setAttribute(context, { "entities" : bodies, "attribute" : { "rptName" : name } });
}

// 报告用的名字：重建过程中读不回 setProperty 设的名字，所以另外挂一个属性标签
function rptName(context is Context, ent is Query) returns string
{
    for (var a in getAttributes(context, { "entities" : ent }))
    {
        if (a is map && a.rptName != undefined)
        {
            return a.rptName;
        }
    }
    return "undefined";
}

// 配合连接器：挂在 owner 零件上，随零件插入装配。zAxis = 滑动 / 转动轴，xAxis 必须和 zAxis 垂直
function connectorX(context is Context, id is Id, owner is Query, name is string, origin is Vector, zAxis is Vector, xAxis is Vector)
{
    opMateConnector(context, id, { "coordSystem" : coordSystem(origin, xAxis, zAxis), "owner" : owner });
    try silent
    {
        setProperty(context, { "entities" : qCreatedBy(id, EntityType.BODY), "propertyType" : PropertyType.NAME, "value" : name });
    }
    setAttribute(context, { "entities" : qCreatedBy(id, EntityType.BODY), "attribute" : { "rptName" : name } });
}

// 常用写法：zAxis 沿 x 时 xAxis 取 +y，否则取 +x
function connector(context is Context, id is Id, owner is Query, name is string, origin is Vector, zAxis is Vector)
{
    const xa = (abs(zAxis[0]) > 0.9) ? vector(0, 1, 0) : vector(1, 0, 0);
    connectorX(context, id, owner, name, origin, zAxis, xa);
}

function fmt(p is Vector) returns string
{
    return "(" ~ round(p[0] / MM) ~ ", " ~ round(p[1] / MM) ~ ", " ~ round(p[2] / MM) ~ ")";
}

// 检查报告：打印到 FeatureScript 控制台。格式固定，cad/fs_tool.py check 按这个格式读
function dfmt(d is Vector) returns string
{
    return "(" ~ (round(d[0] * 100) / 100) ~ ", " ~ (round(d[1] * 100) / 100) ~ ", " ~ (round(d[2] * 100) / 100) ~ ")";
}

// 报告出任何错都只打印 "REPORT ERROR ..."，不会让特征失败、零件消失
function printReport(context is Context, id is Id, title is string)
{
    try
    {
        const parts = evaluateQuery(context, qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.SOLID));
        const mcs = evaluateQuery(context, qBodyType(qCreatedBy(id, EntityType.BODY), BodyType.MATE_CONNECTOR));
        println("=== " ~ title ~ " | parts " ~ size(parts) ~ " | connectors " ~ size(mcs) ~ " ===");
        for (var b in parts)
        {
            try
            {
                const nm = rptName(context, b);
                const bb = evBox3d(context, { "topology" : b, "tight" : true });
                println("PART " ~ nm ~ " | min " ~ fmt(bb.minCorner) ~ " max " ~ fmt(bb.maxCorner));
            }
            catch (e)
            {
                println("REPORT ERROR part: " ~ toString(e));
            }
        }
        for (var m in mcs)
        {
            var nm = rptName(context, m);
            if (nm == "undefined")
            {
                nm = "unnamed";
            }
            try
            {
                const cs = evMateConnector(context, { "mateConnector" : m });
                println("MC " ~ nm ~ " | at " ~ fmt(cs.origin) ~ " z " ~ dfmt(cs.zAxis));
            }
            catch (e)
            {
                println("MC " ~ nm);
                println("REPORT ERROR connector: " ~ toString(e));
            }
        }
    }
    catch (e)
    {
        println("REPORT ERROR: " ~ toString(e));
    }
}

// ================================================================ 标准件（不要改）
// 用法：先在局部坐标里建好，再用 place 放到 cs 上。cs = frame(x, y, z, 局部 x 轴, 局部 z 轴)，局部 y = z × x。
// 尺寸按常见型号取（HIWIN HGR20 / HGH20 等，外形近似），只为看起来像真件。

function frame(x, y, z, xAxis is Vector, zAxis is Vector) returns CoordSystem
{
    return coordSystem(v(x, y, z), xAxis, zAxis);
}

function place(context is Context, id is Id, bodies is Query, cs is CoordSystem)
{
    opTransform(context, id, { "bodies" : bodies, "transform" : toWorld(cs) });
}

// 直线导轨 HGR20：局部 y = 安装面法线（导轨从 y 0 长到 18），沿局部 z 从 0 到 len；两侧各一条钢珠沟
function stdRail(context is Context, id is Id, cs is CoordSystem, len) returns Query
{
    const w = 20;
    const h = 18;
    const g = 1.5;
    const body = polyPrism(context, id + "p", xyPlane(0),
        [[-w / 2, 0], [w / 2, 0], [w / 2, h * 0.5], [w / 2 - g, h * 0.62], [w / 2, h * 0.74], [w / 2, h],
         [-w / 2, h], [-w / 2, h * 0.74], [-w / 2 + g, h * 0.62], [-w / 2, h * 0.5]], vector(0, 0, 1), len);
    place(context, id + "pl", body, cs);
    return body;
}

// 滑块 HGH20：骑在 stdRail 上（同一个 cs，局部 z 是滑动方向，滑块中心在 z = 0）。
// 外形 44 宽、从安装面 y 4 到 30；底部倒 U 槽包住导轨；顶面 4 个螺孔；两端密封条槽
function stdBlock(context is Context, id is Id, cs is CoordSystem, len) returns Query
{
    const body = boxMM(context, id + "b", -22, 22, 4, 30, -len / 2, len / 2);
    filletAt(context, id + "f", body, [[-22, 30, 0], [22, 30, 0]], 2);
    var tools = [boxMM(context, id + "slot", -10.5, 10.5, 3, 18.5, -len / 2 - 1, len / 2 + 1)];
    tools = append(tools, boxMM(context, id + "s1", -23, 23, 29, 31, len / 2 - 7, len / 2 - 5));
    tools = append(tools, boxMM(context, id + "s2", -23, 23, 29, 31, -len / 2 + 5, -len / 2 + 7));
    var i = 0;
    for (var sx in [-15, 15])
    {
        for (var sz in [-len / 4, len / 4])
        {
            tools = append(tools, cylY(context, id + ("h" ~ i), sx, 24, 31, sz, 2.5));
            i += 1;
        }
    }
    cut(context, id + "c", body, qUnion(tools));
    place(context, id + "pl", body, cs);
    return body;
}

// 电机（伺服 / 无刷 / 减速电机通用外形）：局部 z = 轴伸出方向。法兰在 z −8…0，机身向 −z 长 len，轴伸到 +z
function stdMotor(context is Context, id is Id, cs is CoordSystem, d, len) returns Query
{
    const f = d * 1.1;
    const flange = boxMM(context, id + "fl", -f / 2, f / 2, -f / 2, f / 2, -8, 0);
    filletAt(context, id + "ff", flange, [[-f / 2, -f / 2, -4], [f / 2, -f / 2, -4], [-f / 2, f / 2, -4], [f / 2, f / 2, -4]], f * 0.12);
    const bodyC = cylZ(context, id + "bd", 0, 0, -8 - len, -8, d / 2);
    const cap = cylZ(context, id + "cp", 0, 0, -18 - len, -8 - len, d * 0.42);
    const shaft = cylZ(context, id + "sh", 0, 0, -1, d * 0.4, max(3, d * 0.1));
    const gland = cylX(context, id + "gl", d / 2 - 2, d / 2 + 8, 0, -8 - len * 0.7, max(3, d * 0.08));
    const all = qUnion([flange, bodyC, cap, shaft, gland]);
    join(context, id + "j", all);
    place(context, id + "pl", all, cs);
    return all;
}

// V 槽导轮：局部 z = 轮轴。两个圆锥对接成 V 槽（槽深 = 0.35 × 轮宽），中间轮毂
function stdVWheel(context is Context, id is Id, cs is CoordSystem, d, w) returns Query
{
    const r = d / 2;
    const rv = r - w * 0.35;
    fCone(context, id + "c1", { "bottomCenter" : v(0, 0, -w / 2), "topCenter" : v(0, 0, 0), "bottomRadius" : r * MM, "topRadius" : rv * MM });
    fCone(context, id + "c2", { "bottomCenter" : v(0, 0, 0), "topCenter" : v(0, 0, w / 2), "bottomRadius" : rv * MM, "topRadius" : r * MM });
    const hub = cylZ(context, id + "hb", 0, 0, -w / 2 - 3, w / 2 + 3, r * 0.3);
    const all = qUnion([qCreatedBy(id + "c1", EntityType.BODY), qCreatedBy(id + "c2", EntityType.BODY), hub]);
    join(context, id + "j", all);
    place(context, id + "pl", all, cs);
    return all;
}

// 链轮 / 带轮（近似）：局部 z = 轮轴，节圆半径 r，厚 t，n 个齿（外缘开 n 个半圆缺口）
function stdSprocket(context is Context, id is Id, cs is CoordSystem, r, t, n) returns Query
{
    const disc = cylZ(context, id + "d", 0, 0, -t / 2, t / 2, r + 2);
    var tools = [];
    for (var i = 0; i < n; i += 1)
    {
        const a = (360 / n * i) * degree;
        tools = append(tools, cylZ(context, id + ("n" ~ i), (r + 2) * cos(a), (r + 2) * sin(a), -t, t, r * sin(180 / n * degree) * 0.6));
    }
    cut(context, id + "c", disc, qUnion(tools));
    const hub = cylZ(context, id + "hb", 0, 0, -t / 2 - 4, t / 2 + 4, r * 0.35);
    const all = qUnion([disc, hub]);
    join(context, id + "j", all);
    place(context, id + "pl", all, cs);
    return all;
}

// 耳板（铰接用）：局部 y 从 0（根部）到 L（孔心），厚度沿局部 z 从 0 到 t，宽 w，端部半圆，孔径 holeD
function stdLug(context is Context, id is Id, cs is CoordSystem, w, L, t, holeD) returns Query
{
    const plate = boxMM(context, id + "p", -w / 2, w / 2, 0, L, 0, t);
    const end = cylZ(context, id + "e", 0, L, 0, t, w / 2);
    const all = qUnion([plate, end]);
    join(context, id + "j", all);
    cut(context, id + "h", all, cylZ(context, id + "hc", 0, L, -1, t + 1, holeD / 2));
    place(context, id + "pl", all, cs);
    return all;
}

// 销轴：沿局部 z 从 0 到 len，直径 d，z = 0 端带一个薄头
function stdPin(context is Context, id is Id, cs is CoordSystem, d, len) returns Query
{
    const all = qUnion([cylZ(context, id + "s", 0, 0, 0, len, d / 2), cylZ(context, id + "hd", 0, 0, -3, 0, d * 0.8)]);
    join(context, id + "j", all);
    place(context, id + "pl", all, cs);
    return all;
}

// ================================================================ 零件函数

function sx(s, x)
{
    return s * x;
}

// 沿 X 拉伸的 (y, z) 截面；xa、xb 是已按侧别换算的两端
function prismX(context is Context, id is Id, xa, xb, pts is array) returns Query
{
    return polyPrism(context, id, yzPlane(min(xa, xb)), pts, vector(1, 0, 0), abs(xb - xa));
}

// 关键尺寸（右件局部，绝对 mm）
function shGeo() returns map
{
    const c = P_stow_x;
    const ry0 = P_sh_y0 + ROOT_Y0;
    const ry1 = ry0 + ROOT_L;
    const yTip = P_sh_y0 + P_sh_L;
    const z0 = P_zsh;
    const zTop = z0 + P_sh_root_h;
    const drumY = (ry0 + ry1) / 2;
    const drumZ = zTop - 3 - DRUM_R;                 // 滚筒顶比根部块顶低 3 mm
    const noseY = yTip - NOSE_R;
    const noseZ = z0 + BELT_T + NOSE_R;              // 鼻辊：绕过它的回程带底面 = 铲底，唇口厚 = 两层带 + Ø12 = sh_lip
    return { "c" : c, "ry0" : ry0, "ry1" : ry1, "yTip" : yTip, "z0" : z0, "zTop" : zTop,
        "drumY" : drumY, "drumZ" : drumZ, "noseY" : noseY, "noseZ" : noseZ,
        "hw" : P_sh_w / 2 };
}

// 带面顶高随 y 线性变化：滚筒顶 → 鼻辊顶
function beltTop(g is map, y)
{
    const za = g.drumZ + DRUM_R + BELT_T;            // 带面外表面（上带绕在滚筒 / 鼻辊外面）
    const zb = g.noseZ + NOSE_R + BELT_T;
    return za + (zb - za) * (y - g.drumY) / (g.noseY - g.drumY);
}

// 根部块：整块减去滚筒腔和顶部开窗（看得见滚筒、带从这里出）
function rootBlock(context is Context, id is Id, s, g is map) returns Query
{
    const c = g.c;
    const body = boxMM(context, id + "b", sx(s, c - g.hw), sx(s, c + g.hw), g.ry0, g.ry1, g.z0, g.zTop);
    cut(context, id + "c", body, qUnion([
        cylX(context, id + "pk", sx(s, c - g.hw + 6), sx(s, c + g.hw - 6), g.drumY, g.drumZ, DRUM_R + BELT_T + 1),
        // 前壁两道带槽：上带、回程带从这里穿出根部块
        boxMM(context, id + "su", sx(s, c - g.hw + 6), sx(s, c + g.hw - 6), g.drumY, g.ry1 + 1, g.drumZ + DRUM_R - 2, g.zTop + 1),
        boxMM(context, id + "sl", sx(s, c - g.hw + 6), sx(s, c + g.hw - 6), g.drumY, g.ry1 + 1, g.drumZ - DRUM_R - BELT_T - 1, g.drumZ - DRUM_R + 3),
        boxMM(context, id + "win", sx(s, c - g.hw + 6), sx(s, c + g.hw - 6), g.drumY - 20, g.drumY + 20, g.drumZ + 12, g.zTop + 1)]));
    return body;
}

// 侧梁（楔形，沿 X 宽 BEAM_W）；k = -1 近中线侧，+1 远心侧
function sideBeam(context is Context, id is Id, s, g is map, k) returns Query
{
    const xa = g.c + k * g.hw;
    const xb = g.c + k * (g.hw - BEAM_W);
    const zb0 = g.z0 + SLIDE_T;
    if (k > 0)
    {
        // 10-17 远心侧梁：顶面全长平齐导轨顶（原楔形梁前段比导轨低，导轨前 70 mm 悬空）；梁里走 J15 同步带
        const zR = g.z0 + RAIL_Z0 + RAIL_H;
        return prismX(context, id, sx(s, xa), sx(s, xb),
            [[g.ry1, zb0], [g.yTip, zb0], [g.yTip, g.noseZ + NOSE_R], [g.yTip - 4, zR], [g.ry1, zR]]);
    }
    // 10-16 细化：前端加高成鼻辊轴座（顶 = 鼻辊顶），梁顶全长都在带面以下约 1 mm；原来梁前端比鼻辊轴还低，鼻辊悬空
    return prismX(context, id, sx(s, xa), sx(s, xb),
        [[g.ry1, zb0], [g.yTip, zb0], [g.yTip, g.noseZ + NOSE_R], [g.noseY - 15, g.noseZ + NOSE_R], [g.ry1, beltTop(g, g.ry1) - BELT_T]]);
}

// 鼻辊轴：穿过两根侧梁前端的轴座（梁上镗孔），和鼻辊并成一件
function noseAxle(context is Context, id is Id, s, g is map, beams is Query) returns Query
{
    cut(context, id + "bore", beams, cylX(context, id + "bc", sx(s, g.c - g.hw - 1), sx(s, g.c + g.hw + 1), g.noseY, g.noseZ, NOSE_AX + 0.2));
    return cylX(context, id + "ax", sx(s, g.c - g.hw + 3), sx(s, g.c + g.hw - 3), g.noseY, g.noseZ, NOSE_AX);
}

// J15 拖车导轨两端：后端橡胶缓冲块（在导轨起点之前）、前端缓冲块（导轨末端截短 8 mm 让位）、后端限位开关（导轨上方）
function railStops(context is Context, id is Id, s, g is map, rail is Query) returns map
{
    const xa = sx(s, g.c + g.hw);
    const xb = sx(s, g.c + g.hw + RAIL_W);
    const z0 = g.z0 + RAIL_Z0;
    cut(context, id + "rc", rail, boxMM(context, id + "rk", xa, xb, g.yTip - 11, g.yTip, z0 - 1, z0 + RAIL_H + 1));
    const bufR = boxMM(context, id + "br", xa, xb, g.ry1 + 2, g.ry1 + 9, z0, z0 + RAIL_H);
    const bufF = boxMM(context, id + "bf", xa, xb, g.yTip - 10, g.yTip - 3, z0, z0 + RAIL_H);
    // 10-17：限位开关坐在后缓冲块和梁顶上（梁顶改平后原位置悬空），探头朝 +Y 对着停放的拖车后滑块；拖车夹带片在它前面经过
    const swb = boxMM(context, id + "sw", sx(s, g.c + g.hw - 2), xb, g.ry1 + 2, g.ry1 + 9, z0 + RAIL_H, z0 + RAIL_H + 12);
    const swp = cylY(context, id + "sp", sx(s, g.c + g.hw + 5), g.ry1 + 9, g.ry1 + 11, z0 + RAIL_H + 7, 2);
    const sw = qUnion([swb, swp]);
    join(context, id + "swj", sw);
    return { "buf" : qUnion([bufR, bufF]), "sw" : sw };
}

// J15 导轨截面（XZ 面）：x 从侧梁外面 xa 伸出 RAIL_W，z 高 RAIL_H；上下两面中线各一条 V 形滚道（深 RG_D、半宽 RG_W）
function railProfile(context is Context, id is Id, s, g is map) returns Query
{
    const xa = g.c + g.hw;
    const xm = xa + RAIL_W / 2;
    const zb = g.z0 + RAIL_Z0;
    const zt = zb + RAIL_H;
    const pts = [[sx(s, xa), zb], [sx(s, xm - RG_W), zb], [sx(s, xm), zb + RG_D], [sx(s, xm + RG_W), zb], [sx(s, xa + RAIL_W), zb],
        [sx(s, xa + RAIL_W), zt], [sx(s, xm + RG_W), zt], [sx(s, xm), zt - RG_D], [sx(s, xm - RG_W), zt], [sx(s, xa), zt]];
    return polyPrism(context, id, xzPlane(g.ry1 + 10), pts, vector(0, 1, 0), g.yTip - 3 - g.ry1 - 10);
}

// J15 拖车同步带电机：装在根部块远心侧外面（支架板贴根部块），轴朝里穿进根部块，轴端套主动带轮（10-17：轴心降到带轮高 BT_ZC）
function pullerMotor(context is Context, id is Id, s, g is map, root is Query) returns map
{
    const zc = g.z0 + BT_ZC;
    const xf = g.c + g.hw + 4;                               // 电机法兰面
    cut(context, id + "rb", root, cylX(context, id + "rh", sx(s, g.c + g.hw - 10), sx(s, g.c + g.hw + 1), g.drumY, zc, 4));
    const brk = boxMM(context, id + "bk", sx(s, g.c + g.hw), sx(s, xf), g.drumY - 18, g.drumY + 18, g.z0 + 4, g.zTop - 6);
    cut(context, id + "bh", brk, cylX(context, id + "bhc", sx(s, g.c + g.hw - 1), sx(s, xf + 1), g.drumY, zc, 4));
    const mot = stdMotor(context, id + "m", frame(sx(s, xf), g.drumY, zc, vector(0, 1, 0), vector(-s, 0, 0)), MOT_D, MOT_L);
    return { "brk" : brk, "mot" : mot };
}

// J15 同步带传动（10-17）：根部块和远心侧梁里铣一条槽道（带宽方向沿 X），主动带轮套在电机轴上（根部块里），
// 从动带轮在铲尖后 BT_YF；闭合 GT2 带环在两轮之间。梁顶在拖车行程内开一条窄缝，拖车后滑块的夹带片从缝里插下去夹住上带。
// 主动带轮内装摩擦式扭矩限制器（外形不另画）。带、轮的转动不做动画
function timingBelt(context is Context, id is Id, s, g is map, root is Query, beam is Query) returns map
{
    const xo = g.c + g.hw;
    const zc = g.z0 + BT_ZC;
    const yr = g.drumY;
    const yf = g.yTip - BT_YF;
    const ch = BT_RP + BT_T + 1.5;
    cut(context, id + "ch", qUnion([root, beam]), qUnion([
        boxMM(context, id + "cb", sx(s, xo - BT_XI - 1), sx(s, xo - BT_XO + 1), yr - ch - 2, yf + ch + 2, zc - ch, zc + ch),
        boxMM(context, id + "sl", sx(s, xo - BT_XI + (BT_XI - BT_XO - SLOT_W) / 2), sx(s, xo - BT_XO - (BT_XI - BT_XO - SLOT_W) / 2), g.ry1 + 2, g.yTip - 60, zc + ch - 1, g.z0 + RAIL_Z0 + RAIL_H + 1)]));
    const po = concatenateArrays([arcPts(yf, zc, BT_RP + BT_T, 90, -90, 10), arcPts(yr, zc, BT_RP + BT_T, -90, -270, 10)]);
    const pi = concatenateArrays([arcPts(yf, zc, BT_RP, 90, -90, 10), arcPts(yr, zc, BT_RP, -90, -270, 10)]);
    const belt = prismX(context, id + "bo", sx(s, xo - BT_XI), sx(s, xo - BT_XO), po);
    cut(context, id + "bc", belt, prismX(context, id + "bi", sx(s, xo - BT_XI - 1), sx(s, xo - BT_XO + 1), pi));
    // 主动带轮（电机轴穿过轮毂孔）
    const pr = cylX(context, id + "pr", sx(s, xo - BT_XI), sx(s, xo - BT_XO), yr, zc, BT_RP);
    cut(context, id + "prb", pr, cylX(context, id + "prh", sx(s, xo - BT_XI - 1), sx(s, xo - BT_XO + 1), yr, zc, 3));
    // 从动带轮 + 短轴（轴两端顶在槽道两壁上）
    const pf = qUnion([cylX(context, id + "pf", sx(s, xo - BT_XI), sx(s, xo - BT_XO), yf, zc, BT_RP),
        cylX(context, id + "pa", sx(s, xo - BT_XI - 1), sx(s, xo - BT_XO + 1), yf, zc, 2)]);
    join(context, id + "pfj", pf);
    return { "belt" : belt, "pulleys" : qUnion([pr, pf]) };
}

// 托板（斜面，夹在两根侧梁之间）
function tray(context is Context, id is Id, s, g is map) returns Query
{
    const x = g.hw - BEAM_W;
    const y1 = g.noseY - NOSE_R - 2;
    return prismX(context, id, sx(s, g.c - x), sx(s, g.c + x),
        [[g.ry1, beltTop(g, g.ry1) - BELT_T - TRAY_T], [y1, beltTop(g, y1) - BELT_T - TRAY_T], [y1, beltTop(g, y1) - BELT_T], [g.ry1, beltTop(g, g.ry1) - BELT_T]]);
}

// 圆弧采样点（(y, z) 平面，角度单位度，从 a0 走到 a1，含两端）
function arcPts(yc, zc, r, a0, a1, n) returns array
{
    var pts = [];
    for (var i = 0; i <= n; i += 1)
    {
        const a = (a0 + (a1 - a0) * i / n) * degree;
        pts = append(pts, [yc + r * cos(a), zc + r * sin(a)]);
    }
    return pts;
}

// 张紧小辊位置：铲尖后 SNUB_DY，底面 = 回程带内面（底滑板顶 + 0.5 + 带厚）
function snubYZ(g is map) returns array
{
    return [g.noseY - SNUB_DY, g.z0 + SLIDE_T + 0.5 + BELT_T + SNUB_R];
}

// 三条闭合带环（10-16）：上带从根部滚筒顶往前走、在鼻辊处折返；回程带从鼻辊底（= 铲底，唇口）斜上到张紧小辊下面，
// 再贴着底滑板上面走回滚筒底、绕滚筒后背回到顶。外轮廓减内轮廓，沿 X 拉伸
function belts(context is Context, id is Id, s, g is map) returns Query
{
    const inner = g.hw - BEAM_W - 1;
    const w = (2 * inner - 2 * BELT_GAP) / 3;
    const sn = snubYZ(g);
    const po = concatenateArrays([arcPts(g.noseY, g.noseZ, NOSE_R + BELT_T, 90, -90, 8), [[sn[0], sn[1] - SNUB_R - BELT_T]],
        arcPts(g.drumY, g.drumZ, DRUM_R + BELT_T, -90, -270, 14)]);
    const pi = concatenateArrays([arcPts(g.noseY, g.noseZ, NOSE_R, 90, -90, 8), [[sn[0], sn[1] - SNUB_R]],
        arcPts(g.drumY, g.drumZ, DRUM_R, -90, -270, 14)]);
    var out = [];
    for (var i = 0; i < 3; i += 1)
    {
        const xa = g.c - inner + i * (w + BELT_GAP);
        const b = prismX(context, id + ("b" ~ i), sx(s, xa), sx(s, xa + w), po);
        cut(context, id + ("c" ~ i), b, prismX(context, id + ("i" ~ i), sx(s, xa - 1), sx(s, xa + w + 1), pi));
        out = append(out, b);
    }
    return qUnion(out);
}

// 张紧小辊：两端顶在侧梁内侧面上（轴座不画）
function snubRoller(context is Context, id is Id, s, g is map) returns Query
{
    const sn = snubYZ(g);
    return cylX(context, id, sx(s, g.c - g.hw + BEAM_W), sx(s, g.c + g.hw - BEAM_W), sn[0], sn[1], SNUB_R);
}
// 两侧 45° 导入侧裙（UHMW 三角条，贴在侧梁外面下角）
function skirts(context is Context, id is Id, s, g is map) returns Query
{
    var out = [];
    for (var k in [-1, 1])
    {
        const xo = g.c + k * g.hw;
        const pl = xzPlane(g.ry1);
        out = append(out, polyPrism(context, id + ("k" ~ (k + 1)), pl,
            [[sx(s, xo), g.z0], [sx(s, xo), g.z0 + SKIRT], [sx(s, xo + k * SKIRT), g.z0 + SKIRT]], vector(0, 1, 0), g.yTip - g.ry1));
    }
    return qUnion(out);
}

// J12 铲侧铰耳 ×2（铰销孔 + J13 竖直锁孔，D20 人工翻折）。J15 同步带驱动已改成 pullerMotor
function shPlaceholders(context is Context, id is Id, s, g is map) returns map
{
    const c = g.c;
    var lugs = [];
    for (var k in [-1, 1])
    {
        const xa = sx(s, c + k * PH_HJ_X0);
        const xb = sx(s, c + k * (PH_HJ_X0 + PH_HJ_T));
        const lug = qUnion([boxMM(context, id + ("lp" ~ (k + 1)), xa, xb, PH_HJ_Y, g.ry0, PH_HJ_Z - 8, PH_HJ_Z + 8),
            cylX(context, id + ("le" ~ (k + 1)), xa, xb, PH_HJ_Y, PH_HJ_Z, 8)]);
        join(context, id + ("lj" ~ (k + 1)), lug);
        // 10-17：原 J13 锁孔（D23 压低铰心后已落在耳板外、不切任何材料）删除；J13 锁销不在 CAD 中表达
        cut(context, id + ("lh" ~ (k + 1)), lug, cylX(context, id + ("lc" ~ (k + 1)), xa - s * 1, xb + s * 1, PH_HJ_Y, PH_HJ_Z, PH_HJ_PIN));
        lugs = append(lugs, lug);
    }
    return { "lugs" : qUnion(lugs) };
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 shovel", "Feature Type Description" : "T07: belt shovel (root block, wedge frame, 3 belts, nose roller, far-side rail)" }
export const b2Shovel = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        // 勾上 = 左件（-X），不勾 = 右件（+X）。直接按 -X 坐标建，不经过镜像
        annotation { "Name" : "Left side", "Default" : false }
        definition.left is boolean;
        annotation { "Name" : "Skid extension",
                     "Description" : "Adds thickness below the existing UHMW skid for a floor-contact fit check." }
        isLength(definition.skidExtension, { (millimeter) : [0, 0, P_lip_gap] } as LengthBoundSpec);
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const s = definition.left ? -1 : 1;
        const t = definition.left ? "_L" : "_R";
        const g = shGeo();
        const c = g.c;
        const root = rootBlock(context, id + "root", s, g);
        const drum = cylX(context, id + "drum", sx(s, c - g.hw + 8), sx(s, c + g.hw - 8), g.drumY, g.drumZ, DRUM_R);
        const bIn = sideBeam(context, id + "beamIn", s, g, -1);
        const bOut = sideBeam(context, id + "beamOut", s, g, 1);
        const tr = tray(context, id + "tray", s, g);
        const bl = belts(context, id + "belt", s, g);
        const nose = cylX(context, id + "nose", sx(s, c - g.hw + BEAM_W + 1), sx(s, c + g.hw - BEAM_W - 1), g.noseY, g.noseZ, NOSE_R);
        // 只向下加厚；滑板顶面仍给回程带留出原有净空，长度也仍在张紧小辊前截止。
        const slide = boxMM(context, id + "slide", sx(s, c - g.hw), sx(s, c + g.hw), g.ry1,
                            snubYZ(g)[0] - SNUB_R - 2, g.z0 - definition.skidExtension / MM, g.z0 + SLIDE_T);
        const sk = skirts(context, id + "skirt", s, g);
        // J15 导轨（MGN15 级，10-16 细化）：侧装在远心侧梁外面，上下两面各一条 V 形滚道，拖车滑块包住它、中间夹两排钢珠
        const rail = railProfile(context, id + "rail", s, g);
        const ph = shPlaceholders(context, id + "ph", s, g);
        // 10-16 细化：鼻辊轴、导轨两端缓冲 / 限位、J15 电机、倒圆
        const ax = noseAxle(context, id + "nax", s, g, qUnion([bIn, bOut]));
        join(context, id + "noseJ", qUnion([nose, ax]));
        const st = railStops(context, id + "rst", s, g, rail);
        const pm = pullerMotor(context, id + "j15", s, g, root);
        const tb = timingBelt(context, id + "j15b", s, g, root, bOut);
        try silent
        {
            filletAt(context, id + "frt", root, [[sx(s, c), g.ry0, g.zTop], [sx(s, c), g.ry1, g.zTop]], 3);
        }
        for (var k in [-1, 1])
        {
            const bq = (k < 0) ? bIn : bOut;
            const zm = (g.z0 + SLIDE_T + g.noseZ + NOSE_R) / 2;
            try silent
            {
                filletAt(context, id + ("fbt" ~ (k + 1)), bq, [[sx(s, c + k * g.hw), g.yTip, zm], [sx(s, c + k * (g.hw - BEAM_W)), g.yTip, zm]], 4);
            }
        }

        paint(context, root, "B2_shovel_root" ~ t, C_ALU);
        paint(context, drum, "B2_shovel_drum" ~ t, C_BRACKET);
        paint(context, bIn, "B2_shovel_beam_in" ~ t, C_ALU);
        paint(context, bOut, "B2_shovel_beam_out" ~ t, C_ALU);
        paint(context, tr, "B2_shovel_tray" ~ t, C_ALU);
        paint(context, bl, "B2_shovel_belt" ~ t, C_RUBBER);
        paint(context, snubRoller(context, id + "snub", s, g), "B2_shovel_snub_roller" ~ t, C_BRACKET);
        paint(context, nose, "B2_shovel_nose" ~ t, C_BRACKET);
        paint(context, slide, "B2_shovel_slide" ~ t, C_RUBBER);
        paint(context, sk, "B2_shovel_skirt" ~ t, C_RUBBER);
        paint(context, rail, "B2_shovel_rail" ~ t, C_BRACKET);
        paint(context, ph.lugs, "B2_shovel_J12_lug" ~ t, C_BRACKET);
        paint(context, st.buf, "B2_shovel_J15_buffer" ~ t, C_RUBBER);
        paint(context, st.sw, "B2_shovel_J15_limit_switch" ~ t, C_BRACKET);
        paint(context, pm.brk, "B2_shovel_J15_motor_bracket" ~ t, C_BRACKET);
        paint(context, pm.mot, "B2_shovel_J15_motor" ~ t, C_BRACKET);
        paint(context, tb.belt, "B2_shovel_J15_timing_belt" ~ t, C_RUBBER);
        paint(context, tb.pulleys, "B2_shovel_J15_pulley" ~ t, C_BRACKET);
        // 连接器（临时位置；正式值整合时改坐标，名字不变）
        // J12 铲折叠铰：与 MC_J12_drop 同一点，轴沿 ±X
        connector(context, id + "mcJ12", root, "MC_J12_shovel" ~ t, v(s * c, PH_HJ_Y, PH_HJ_Z), vector(s, 0, 0));
        // J15 拖车滑台：导轨中线上、拖车零位处（与 MC_J15_puller 同一点），轴沿 +Y
        connector(context, id + "mcJ15", rail, "MC_J15_shovel" ~ t, v(s * (c + g.hw + RAIL_W), g.ry1 + 12, g.z0 + RAIL_Z0 + RAIL_H / 2), vector(0, 1, 0));
        if (definition.report)
        {
            printReport(context, id, "B2 shovel" ~ t);
        }
    }, { left : false, skidExtension : 0 * MM, report : false });
