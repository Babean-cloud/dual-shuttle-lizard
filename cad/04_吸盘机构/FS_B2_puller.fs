FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_puller：吸盘拖车刚体（骨架 §2.4 的 T10，左右各一，Left side 选侧）= 拖车竖板 + 两只 MGN15 滑块
//   + 顶部悬臂 + 摆臂转轴轴承座 + 固定侧分度盘（4 个分度孔；锁销装在 T11 锁止块里）。B2_运动副 J15、J16。
// 坐标同 B2_骨架 §0；FS 里单位 mm。零位：拖车停在导轨后端，摆臂转轴与 T11 摆臂一致：
//   x = stow_x + sh_w/2 + arm_off，y = sh_y0 + PARK_OFF，z = zb_rcv + sh_t + pad_z。
// 导轨（T07）：侧装在铲远心侧梁外面，x = 外缘 .. 外缘 + 10，z = zb_rcv + 13 .. +28；滑块从外侧骑在导轨上。
// 分度板在摆臂轮毂和 J16 锁止块下面（留 1 mm）；摆臂锁止块里的弹簧销向下插进分度孔（锁销本体归 T11）。
// 10-16 细化：锁销改到臂方向的反侧，分度板改 D 形只留转轴外侧（原整圆 R60 伸进行李通道 30 mm）；
//   加轴承座法兰、悬臂加强筋、竖板减重孔、滑块倒角 / 黄油嘴 / 端部密封片。
// D24（10-16）：锁销 + 电磁铁装在摆臂轮毂法兰上（T11），本件只有固定 D 形分度板；转轴下方蜗轮电机（swingDrive）；风机在竖板外侧。
// 不属于本刚体：导轨（T07）、摆臂及转轴（T11）、同步带（未建模）。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS stow_x sh_w sh_t zsh pad_z arm_off sh_y0 piv_d lock_r lock_d pul_pitch
const P_stow_x = 250;   // stow_x = 0.25 m
const P_sh_w = 460;   // sh_w = 0.46 m
const P_sh_t = 35;   // sh_t = 0.035 m
const P_zsh = 170;   // zsh = 0.17 m
const P_pad_z = 130;   // pad_z = 0.13 m
const P_arm_off = 50;   // arm_off = 0.05 m
const P_sh_y0 = 905;   // sh_y0 = 0.905 m
const P_piv_d = 12;   // piv_d = 0.012 m
const P_lock_r = 40;   // lock_r = 0.04 m
const P_lock_d = 10;   // lock_d = 0.01 m
const P_pul_pitch = 50;   // pul_pitch = 0.05 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const PARK_OFF = 110;   // 同 T11 摆臂：转轴停放位在铲后缘之前（暂定）
const SHAFT_ADD = 4;    // 同 T11：转轴直径 = piv_d + SHAFT_ADD
const RAIL_X = 10;      // 同 T07：导轨伸出侧梁外的厚度
const RAIL_Z0 = 18;     // 同 T07：导轨底高出铲底（10-16 抬到 18，滑块下沿让开导入侧裙）
const RG_D = 1.2;       // 同 T07：导轨 V 形滚道深
const RG_W = 1.4;       // 同 T07：导轨 V 形滚道半宽
const BLK_LIP = 5;      // 假设：滑块包住导轨上下面的唇厚
const RB_R = 0.85;      // 假设：滑块钢珠半径
const RB_P = 4;         // 假设：钢珠间距（保持架口袋间距）
const SOCK_R = 1.7;     // 假设：滑块滚道弧形凹槽半径（= 保持架外弧 + 0.15）
const CAGE_RI = 0.95;   // 假设：保持架内弧半径（钢珠半径 + 0.10）
const CAGE_RO = 1.55;   // 假设：保持架外弧半径（厚 0.6）
const CAGE_A = 60;      // 假设：保持架包角半角（度）
const CAGE_PR = 1.1;    // 假设：保持架球形口袋半径（袋口 Ø ≈ 1.1 < 钢珠 Ø1.7）
const CAGE_NS = 8;      // 假设：圆弧折线段数
const RAIL_H = 15;      // 同 T07
const RAIL_Y0 = 84;     // 同 T07：导轨后端在 sh_y0 后（根部 74 + 10）
const BLK_T = 16;       // 假设：滑块沿 X 厚
const BLK_L = 30;       // 假设：滑块长
const BLK_PITCH = P_pul_pitch;   // 两滑块间距（参数 pul_pitch）；导轨到铲尖前 3 mm，拖车行程 = 导轨长 − 拖车长 ≈ pul_L
const PL_T = 10;        // 假设：拖车竖板厚
const HUB_Z0 = 15;      // 同 T11：轮毂底在转轴中心下 15
const LOCK_Z0 = 45;     // 同 T11：锁止块底在转轴中心下 45
const SLW_R = 40;       // 假设：摆臂回转驱动外径 Ø80（小型蜗轮回转驱动，D24）
const SLW_H = 36;       // 安装板顶到分度板顶（上轴承柱 + 分度板）
const LOW_H = 30;       // 假设：安装板下面的下轴承座高
const GB_H = 28;        // 假设：摆动蜗轮箱高
const SLW_BORE = 10;    // 假设：回转驱动中心孔半径（摆臂转轴插入）
const SLW_ML = 45;      // 假设：蜗杆电机长
const MNT_T = 8;        // 假设：拖车顶部安装板厚
const DISC_R = 52;      // 假设：分度板外半径（D 形，只留转轴外侧）
const D_IN = 14;        // 假设：D 形分度板伸到转轴内侧的距离（停放吸盘离铲中心 255，转轴在 280，板最里到 266）；须 > SLW_BORE，否则孔与切边相切成非流形
const LW_R = 10;        // 假设：竖板减重孔半径
const SEAL_T = 2;       // 假设：滑块端部密封片厚
const DISC_T = 8;       // 假设：分度盘厚
const HOUSE_R = 20;     // 假设：轴承座外半径（内装 Ø20 级深沟球轴承）
const HOUSE_H = 16;     // 假设：轴承座高
const BLW_R = 30;       // 假设：吸附风机半径（48 V 无刷吸尘风机，约 Ø60 × 46）
const BLW_L = 46;       // 假设：风机机身长（沿 Y）
const IDX_R = P_lock_r;          // 分度孔半径（参数 lock_r，= T11 锁销中心离转轴）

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

function puGeo() returns map
{
    const xr = P_stow_x + P_sh_w / 2 + RAIL_X;             // 导轨外面
    const zr0 = P_zsh + RAIL_Z0;
    const xp = P_stow_x + P_sh_w / 2 + P_arm_off;          // 转轴
    const yp = P_sh_y0 + PARK_OFF;
    const zp = P_zsh + P_sh_t + P_pad_z;
    const zd1 = zp - HUB_Z0;                               // 回转驱动顶面 = 摆臂轮毂底面（D24）
    return { "xr" : xr, "zr0" : zr0, "xp" : xp, "yp" : yp, "zp" : zp, "zd1" : zd1, "zd0" : zd1 - SLW_H,
        "yb0" : P_sh_y0 + RAIL_Y0 + 2 };
}

// 主体（D24 起）：竖板 + 顶部悬臂安装板 + 板下加强筋，并成一个零件；回转驱动坐在安装板上（另成一件）
function pullerBody(context is Context, id is Id, s, g is map) returns Query
{
    const x0 = g.xr + BLK_T;
    const x1 = x0 + PL_T;
    const y0 = g.yb0 - 4;
    const y1 = g.yb0 + BLK_PITCH + BLK_L + 4;
    const plate = boxMM(context, id + "pl", sx(s, x0), sx(s, x1), y0, y1, g.zr0, g.zd0);
    const mnt = boxMM(context, id + "mt", sx(s, x1), sx(s, g.xp + SLW_R + 4), g.yp - SLW_R - 4, g.yp + SLW_R + 4, g.zd0 - MNT_T, g.zd0);
    // 摆臂转轴座（10-16 用户定：恢复插销方案，转轴要插得深）：安装板上方一段轴承柱 + 下方一段轴承座，
    // 上下各一只轴承，转轴穿过约 70 mm；柱顶是固定的 D 形分度板（锁销从上面插下来）
    const col = cylZ(context, id + "cu", sx(s, g.xp), g.yp, g.zd0, g.zd1 - DISC_T, HOUSE_R);
    const low = cylZ(context, id + "cl", sx(s, g.xp), g.yp, g.zd0 - MNT_T - LOW_H, g.zd0 - MNT_T, HOUSE_R);
    const disc = cylZ(context, id + "dc", sx(s, g.xp), g.yp, g.zd1 - DISC_T, g.zd1, DISC_R);
    cut(context, id + "dcut", disc, boxMM(context, id + "dk", sx(s, g.xp - D_IN), sx(s, g.xp - DISC_R - 5), g.yp - DISC_R - 5, g.yp + DISC_R + 5, g.zd1 - DISC_T - 1, g.zd1 + 1));
    const body = qUnion([plate, mnt, col, low, disc]);    join(context, id + "j", body);
    const zh = (g.zr0 + g.zd0 - MNT_T) / 2 - 8;
    var idx = [];
    var ii = 0;
    for (var a in [90, 0, -45, -90])          // 分度孔：锁销在摆臂方向的反侧、半径 IDX_R。停放 → 90°，向里 → 0°，斜向 → −45°，前向 → −90°
    {
        idx = append(idx, cylZ(context, id + ("ix" ~ ii), sx(s, g.xp + IDX_R * cos(a * degree)), g.yp + IDX_R * sin(a * degree), g.zd1 - DISC_T - 1, g.zd1 + 1, P_lock_d / 2));
        ii += 1;
    }
    cut(context, id + "ixc", body, qUnion(idx));
    cut(context, id + "c", body, qUnion([cylZ(context, id + "sh", sx(s, g.xp), g.yp, g.zd0 - MNT_T - LOW_H - 1, g.zd1 + 1, SLW_BORE),
        cylX(context, id + "lw0", sx(s, x0 - 1), sx(s, x1 + 1), g.yb0 + 9, zh, LW_R * 0.7),
        cylX(context, id + "lw1", sx(s, x0 - 1), sx(s, x1 + 1), g.yb0 + 56, zh, LW_R)]));
    try silent
    {
        filletAt(context, id + "fr", body, [[sx(s, (x0 + x1) / 2), y0, g.zr0], [sx(s, (x0 + x1) / 2), y1, g.zr0]], 5);
    }
    return body;
}

// 摆动驱动：蜗轮减速电机，箱体在下轴承座正下方（转轴下端插进蜗轮），电机沿 −Y 横躺
function swingDrive(context is Context, id is Id, s, g is map) returns Query
{
    const zt = g.zd0 - MNT_T - LOW_H;                    // 下轴承座底
    const gb = boxMM(context, id + "gb", sx(s, g.xp - 12), sx(s, g.xp + 20), g.yp - 16, g.yp + 16, zt - GB_H, zt);   // 让开拖车竖板
    const zm = zt - GB_H / 2;
    const mot = cylY(context, id + "mo", sx(s, g.xp), g.yp - 16 - SLW_ML, g.yp - 16, zm, 12);
    const cap = cylY(context, id + "mc", sx(s, g.xp), g.yp - 20 - SLW_ML, g.yp - 16 - SLW_ML, zm, 9);
    const all = qUnion([gb, mot, cap]);
    join(context, id + "j", all);
    try silent { filletAt(context, id + "f", all, [[sx(s, g.xp + 16), g.yp, zt - GB_H / 2]], 3); }
    return all;
}
// 两只 MGN15 滑块（10-16 细化）："凹"字形块从外侧包住导轨的外面和上下两面（离侧梁外面 1 mm），
// 槽的上下面各铣一条与导轨对称的 V 形滚道，中间各夹一排钢珠（见 railBalls）。块外侧有黄油嘴
function blocks(context is Context, id is Id, s, g is map) returns Query
{
    const xa = g.xr - RAIL_X;                              // 侧梁外面 = 导轨安装面
    const xm = xa + RAIL_X / 2;                            // 滚道中线
    var out = [];
    for (var k in [0, 1])
    {
        const y = g.yb0 + k * BLK_PITCH;
        const b = boxMM(context, id + ("b" ~ k), sx(s, xa + 1), sx(s, g.xr + BLK_T), y, y + BLK_L, g.zr0 - BLK_LIP, g.zr0 + RAIL_H + BLK_LIP);
        var tools = [boxMM(context, id + ("sl" ~ k), sx(s, xa), sx(s, g.xr + 0.3), y - 1, y + BLK_L + 1, g.zr0 - 0.3, g.zr0 + RAIL_H + 0.3)];
        for (var zz in [[g.zr0 - 0.15, -1], [g.zr0 + RAIL_H + 0.15, 1]])   // 滑块侧滚道：与球列同轴的弧形凹槽，保持架嵌在里面（同 B2_lift）
        {
            tools = append(tools, cylY(context, id + ("so" ~ k ~ (zz[1] + 1)), sx(s, xm), y - 1, y + BLK_L + 1, zz[0], SOCK_R));
        }
        cut(context, id + ("c" ~ k), b, qUnion(tools));
        try silent
        {
            filletAt(context, id + ("f" ~ k), b, [[sx(s, g.xr + BLK_T), y + BLK_L / 2, g.zr0 - BLK_LIP], [sx(s, g.xr + BLK_T), y + BLK_L / 2, g.zr0 + RAIL_H + BLK_LIP]], 1.5);
        }
        const nip = cylX(context, id + ("n" ~ k), sx(s, g.xr + BLK_T), sx(s, g.xr + BLK_T + 4), y + BLK_L / 2, g.zr0 + RAIL_H / 2, 2);
        var bp = [b, nip];
        if (k == 0)
        {
            // 10-17 J15 夹带片：后滑块上唇向里伸出一块搭板（悬在侧梁顶面上 0.5 mm），搭板下一片 3 mm 夹片从梁顶窄缝插进槽道，
            // 压在同步带上带上（实物是带的两个断头夹在夹片两侧）。夹片 x = 侧梁外面 − 6.5 … − 3.5（窄缝 − 7 … − 3）
            const zt = g.zr0 + RAIL_H;                           // 梁顶 = 导轨顶
            bp = append(bp, boxMM(context, id + "tab", sx(s, xa - 7.5), sx(s, xa + 1.5), y + 8, y + 22, zt + 0.5, zt + 4.5));
            bp = append(bp, boxMM(context, id + "fin", sx(s, xa - 6.5), sx(s, xa - 3.5), y + 8, y + 22, zt - 5.4, zt + 1));
        }
        join(context, id + ("j" ~ k), qUnion(bp));
        out = append(out, b);
    }
    return qUnion(out);
}

// 滑块钢珠：每只滑块上下各一排，坐在导轨 V 形滚道里。为控制零件数，每排只画两端露在外面的两颗（中间的省略），
// 保持架上仍按球距开满口袋，看得出是一整排
function ballYs(y) returns array
{
    var ys = [];
    for (var yq = y + RB_P / 2; yq < y + BLK_L; yq += RB_P)
    {
        ys = append(ys, yq);
    }
    return ys;
}

function railBalls(context is Context, id is Id, s, g is map) returns Query
{
    const xm = g.xr - RAIL_X / 2;
    var out = [];
    var i = 0;
    for (var k in [0, 1])
    {
        const ys = ballYs(g.yb0 + k * BLK_PITCH);
        for (var zc in [g.zr0 - 0.15, g.zr0 + RAIL_H + 0.15])
        {
            for (var yq in [ys[0], ys[size(ys) - 1]])
            {
                opSphere(context, id + ("s" ~ i), { "center" : v(sx(s, xm), yq, zc), "radius" : RB_R * MM });
                out = append(out, qCreatedBy(id + ("s" ~ i), EntityType.BODY));
                i += 1;
            }
        }
    }
    return qUnion(out);
}

// 轴承式保持架（同 B2_lift 的 ballCage）：一条弧形带沿球列（Y）包住钢珠背离导轨的一侧（±CAGE_A），
// 按球距开球形口袋；袋口 Ø 2×sqrt(CAGE_PR² − CAGE_RI²) ≈ 1.1 < 钢珠 Ø1.7 → 钢珠卡在袋里，不会乱跑。
// 保持架嵌在滑块的弧形凹槽（SOCK_R）里，整体在导轨槽（zr0 − 0.3 … zr0 + RAIL_H + 0.3）之外
function railCages(context is Context, id is Id, s, g is map) returns Query
{
    const xm = g.xr - RAIL_X / 2;
    var out = [];
    var i = 0;
    for (var k in [0, 1])
    {
        const y = g.yb0 + k * BLK_PITCH;
        for (var rw in [[g.zr0 - 0.15, -1], [g.zr0 + RAIL_H + 0.15, 1]])   // [球心 z, 背离导轨方向]
        {
            var pts = [];
            for (var n = 0; n <= CAGE_NS; n += 1)
            {
                const a = (CAGE_A - 2 * CAGE_A * n / CAGE_NS) * degree;
                pts = append(pts, [sx(s, xm + CAGE_RI * sin(a)), rw[0] + rw[1] * CAGE_RI * cos(a)]);
            }
            for (var n = 0; n <= CAGE_NS; n += 1)
            {
                const a = (-CAGE_A + 2 * CAGE_A * n / CAGE_NS) * degree;
                pts = append(pts, [sx(s, xm + CAGE_RO * sin(a)), rw[0] + rw[1] * CAGE_RO * cos(a)]);
            }
            const strip = polyPrism(context, id + ("cg" ~ i), xzPlane(y + 0.5), pts, vector(0, 1, 0), BLK_L - 1);
            var pk = [];
            var n = 0;
            for (var yq in ballYs(y))
            {
                opSphere(context, id + ("pk" ~ i ~ "_" ~ n), { "center" : v(sx(s, xm), yq, rw[0]), "radius" : CAGE_PR * MM });
                pk = append(pk, qCreatedBy(id + ("pk" ~ i ~ "_" ~ n), EntityType.BODY));
                n += 1;
            }
            cut(context, id + ("pc" ~ i), strip, qUnion(pk));
            out = append(out, strip);
            i += 1;
        }
    }
    return qUnion(out);
}
// 滑块两端的橡胶密封片（每块前后各一片）
function seals(context is Context, id is Id, s, g is map) returns Query
{
    var out = [];
    for (var k in [0, 1])
    {
        const y = g.yb0 + k * BLK_PITCH;
        out = append(out, boxMM(context, id + ("a" ~ k), sx(s, g.xr + 0.5), sx(s, g.xr + BLK_T - 0.5), y - SEAL_T, y - 0.2, g.zr0 + 0.5, g.zr0 + RAIL_H + 2.5));
        out = append(out, boxMM(context, id + ("p" ~ k), sx(s, g.xr + 0.5), sx(s, g.xr + BLK_T - 0.5), y + BLK_L + 0.2, y + BLK_L + SEAL_T, g.zr0 + 0.5, g.zr0 + RAIL_H + 2.5));
    }
    return qUnion(out);
}

// 吸附风机（10-16 从小车移到拖车）：48 V 无刷吸尘风机，轴沿 Y，靠一块方法兰贴在拖车竖板外侧面，
// 位于转轴轴承座下方、加强筋前面；进气嘴朝前（+Y）接一段短软管到吸盘，只跨 J16、J17 两个关节
function blower(context is Context, id is Id, s, g is map) returns Query
{
    const x1 = g.xr + BLK_T + PL_T;                      // 竖板外侧面
    const yf = g.yp + 20;                                // 法兰前面（让开转轴下方的摆动电机箱 y ≤ yp + 16）
    const xc = x1 + BLW_R + 1;
    const zc = g.zd0 - MNT_T - 4 - BLW_R;               // 顶离安装板 4 mm
    const fl = boxMM(context, id + "fl", sx(s, x1), sx(s, x1 + 2 * BLW_R + 2), yf, yf + 4, zc - BLW_R, zc + BLW_R);
    const bd = cylY(context, id + "bd", sx(s, xc), yf + 4, yf + 4 + BLW_L, zc, BLW_R);
    const cap = cylY(context, id + "cp", sx(s, xc), yf + 4 + BLW_L, yf + 8 + BLW_L, zc, BLW_R - 6);
    const noz = cylY(context, id + "nz", sx(s, xc), yf + 8 + BLW_L, yf + 20 + BLW_L, zc, 9);
    const all = qUnion([fl, bd, cap, noz]);
    join(context, id + "j", all);
    try silent { filletAt(context, id + "f", all, [[sx(s, xc), yf + 4 + BLW_L, zc + BLW_R]], 3); }
    cut(context, id + "c", all, cylY(context, id + "nb", sx(s, xc), yf + 10 + BLW_L, yf + 21 + BLW_L, zc, 6));
    return all;
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 puller", "Feature Type Description" : "T10: suction-pad puller carriage (rail blocks, arm pivot seat, index disc)" }
export const b2Puller = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        // 勾上 = 左件（-X），不勾 = 右件（+X）。直接按 -X 坐标建，不经过镜像
        annotation { "Name" : "Left side", "Default" : false }
        definition.left is boolean;
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const s = definition.left ? -1 : 1;
        const t = definition.left ? "_L" : "_R";
        const g = puGeo();
        const body = pullerBody(context, id + "body", s, g);
        const blk = blocks(context, id + "blk", s, g);
        const sl = seals(context, id + "seal", s, g);
        paint(context, body, "B2_puller_body" ~ t, C_ALU);
        paint(context, blk, "B2_puller_block" ~ t, C_BRACKET);
        paint(context, sl, "B2_puller_seal" ~ t, C_RUBBER);
        paint(context, railBalls(context, id + "rbl", s, g), "B2_puller_J15_balls" ~ t, C_DRIVE);
        paint(context, railCages(context, id + "rcg", s, g), "B2_puller_J15_cage" ~ t, C_RUBBER);
        paint(context, blower(context, id + "blw", s, g), "B2_puller_blower" ~ t, C_BRACKET);
        paint(context, swingDrive(context, id + "swd", s, g), "B2_puller_J16_swing_drive" ~ t, C_BRACKET);
        // 连接器（临时位置）：J15 与 MC_J15_shovel 同一点（导轨中线、+Y）；J16 摆臂转轴与 MC_J16_arm 同一点（+Z）
        connector(context, id + "mcJ15", qNthElement(blk, 0), "MC_J15_puller" ~ t, v(s * g.xr, g.yb0, g.zr0 + RAIL_H / 2), vector(0, 1, 0));
        connector(context, id + "mcJ16", body, "MC_J16_puller" ~ t, v(s * g.xp, g.yp, g.zp), vector(0, 0, 1));
        if (definition.report)
        {
            printReport(context, id, "B2 puller" ~ t);
        }
    }, { left : false, report : false });
