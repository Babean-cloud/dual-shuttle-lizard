FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_drop：铲根座刚体（骨架 §2.4 的 T06，左右各一，Left side 选侧）= 四杆从动边（竖板 + 两个铰心凸台 + 4 根短销）
//   + J12 铲折叠铰耳 ×2 / 铰销（双剪）+ 止推块（铝座 + 淬火钢垫）。J13 人工翻折锁销 D23 后放不下，CAD 不表达（10-17，见 facts D25）。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向，Y 朝墙，Z 向上。FS 里单位 mm。
// 零位：四杆上位 +45°；铰心 J04c / J04d 用 params.py 派生量（与 link / linklo 共用）。
// 竖板夹在同组两根连杆之间（连杆在 stow_x ± LK_XOFF），短销从竖板两侧穿出连杆孔。
// 竖板后面 y >= j04_moving_y - 20：留给两组连杆横撑转 ±45° 时的扫掠（横撑转角离铰心约 35 mm）。
// 铲根座前面（止推面）在 j04_moving_y + DROP_FRONT；皮带铲根部块从这里往前画（T07 照此对接，正式值整合时再定）。
// 不属于本刚体：连杆（T04/T05）、铲根部块与铲侧铰耳（T07）。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS stow_x j04_moving_y j04c_z j04d_z drp_pin zsh sh_root_h pin_d
const P_stow_x = 250;   // stow_x = 0.25 m
const P_j04_moving_y = 905;   // j04_moving_y = 0.905 m
const P_j04c_z = 215;   // j04c_z = 0.215 m
const P_j04d_z = 185;   // j04d_z = 0.185 m
const P_drp_pin = 12;   // drp_pin = 0.012 m
const P_zsh = 170;   // zsh = 0.17 m
const P_sh_root_h = 60;   // sh_root_h = 0.06 m
const P_pin_d = 12;   // pin_d = 0.012 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const LK_T = 10;        // 同 link / linklo：连杆厚
const LK_XOFF = 60;     // 同 link / linklo：连杆对中线的横向偏距（暂定）
const PL_BACK = 20;     // 假设：竖板后面在铰心后 20 mm（横撑扫掠净空约 1 mm）
const PL_T = 16;        // 假设：竖板厚（沿 Y）
const BOSS_R = 10;      // 假设：铰心凸台半径
const PIN_OUT = 8;      // 假设：短销伸出连杆外侧的长度（含销头）
const DROP_FRONT = 13;  // 临时、非接口尺寸：止推面在铰心前 13 mm（= 凸台半径 + 1）
const PH_LUG_X0 = 40;   // 临时、非接口尺寸：J12 铰耳内侧离中线
const PH_LUG_T = 12;    // 临时、非接口尺寸：J12 铰耳厚
const PH_LUG_L = 17;    // 临时、非接口尺寸：J12 铰耳从竖板前面伸出的长度
const PH_HINGE_DZ = -10; // 临时、非接口尺寸：J12 铰心高出铲根顶面（铲顶 = zb_rcv + sh_root_h）
const PH_THR_W = 90;    // 临时、非接口尺寸：止推块宽
const J12_PIN_R = P_pin_d / 2;   // J12 铰销半径（参数 pin_d，铲侧耳孔同径）
const THR_PAD_T = 3;    // 假设：止推面淬火钢垫厚
const LOCK_DY = -4;     // 假设：铲侧竖直锁孔相对 J12 铰心的 y 偏移（在铲侧耳上，B2_shovel 同值）
const LOCK_DZ = -14;    // 假设：铲侧竖直锁孔相对 J12 铰心的 z 偏移
const LOCK_R = 3;       // 假设：竖直锁销半径（Ø6 弹簧插销）
const LOCK_BOSS = 6;    // 假设：锁孔凸台半径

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

// 主体：竖板 + 两个铰心凸台（并成一个零件），开两个减重孔；返回 body
function dropPlate(context is Context, id is Id, s)
{
    const c = P_stow_x;
    const y = P_j04_moving_y;
    const x0 = c - LK_XOFF + LK_T / 2 + 2;     // 离内侧连杆 2 mm
    const x1 = c + LK_XOFF - LK_T / 2 - 2;
    const z0 = P_zsh;                        // 不低于铲底
    const z1 = P_j04c_z + BOSS_R;                // D23：竖板顶不高出带面（上位带面 ≈ 铲根顶 − 1.5）
    const plate = boxMM(context, id + "pl", sx(s, x0), sx(s, x1), y - PL_BACK, y - PL_BACK + PL_T, z0, z1);
    // D23：C 铰凸台只留两端（|x − c| ≥ 40，和 J12 铰耳焊在一起），中间让给皮带铲的 J12 铰耳
    const bc = qUnion([cylX(context, id + "bc", sx(s, x0), sx(s, c - 40), y, P_j04c_z, BOSS_R), cylX(context, id + "bc2", sx(s, c + 40), sx(s, x1), y, P_j04c_z, BOSS_R)]);
    const bd = cylX(context, id + "bd", sx(s, x0), sx(s, x1), y, P_j04d_z, BOSS_R);
    const body = qUnion([plate, bc, bd]);
    join(context, id + "j", body);
    const zm = (P_j04c_z + P_j04d_z) / 2;
    cut(context, id + "h", body, qUnion([
        cylY(context, id + "h1", sx(s, c - 30), y - PL_BACK - 1, y - PL_BACK + PL_T + 1, zm, 7),
        cylY(context, id + "h2", sx(s, c + 30), y - PL_BACK - 1, y - PL_BACK + PL_T + 1, zm, 7)]));
    // 细节：竖板背面两条竖棱、顶面两条横棱倒圆
    const yb = y - PL_BACK;
    try silent { filletAt(context, id + "fb", body, [[sx(s, x0), yb, (z0 + P_j04d_z) / 2], [sx(s, x1), yb, (z0 + P_j04d_z) / 2]], 4); }
    try silent { filletAt(context, id + "ftp", body, [[sx(s, c), yb, z1]], 3); }
    try silent { filletAt(context, id + "ftf", body, [[sx(s, c), yb + PL_T, z1]], 3); }      // 细节：竖板前上棱
    try silent { filletAt(context, id + "fbs", body, [[sx(s, x0), y, P_j04c_z + BOSS_R], [sx(s, x1), y, P_j04c_z + BOSS_R], [sx(s, x0), y, P_j04d_z - BOSS_R], [sx(s, x1), y, P_j04d_z - BOSS_R]], 1.5); }   // 细节：凸台端面外圈
    return body;
}

// 4 根短销：从凸台端面穿过连杆孔伸到外侧，带薄头；每根独立零件，返回 query
function dropPins(context is Context, id is Id, s)
{
    const c = P_stow_x;
    const y = P_j04_moving_y;
    const r = P_drp_pin / 2;
    var pins = [];
    var washers = [];
    var i = 0;
    for (var z in [P_j04c_z, P_j04d_z])
    {
        for (var k in [-1, 1])
        {
            const xin = c + k * (LK_XOFF - LK_T / 2 - 2);          // 凸台端面
            const xout = c + k * (LK_XOFF + LK_T / 2 + PIN_OUT);
            const shaft = cylX(context, id + ("s" ~ i), sx(s, xin), sx(s, xout - k * 3), y, z, r);
            const head = cylX(context, id + ("hd" ~ i), sx(s, xout - k * 3), sx(s, xout), y, z, r * 1.6);
            const p = qUnion([shaft, head]);
            join(context, id + ("j" ~ i), p);
            pins = append(pins, p);
            // 垫圈：连杆外侧面和销头之间（销头内侧再留卡簧，不画）
            const wa = cylX(context, id + ("w" ~ i), sx(s, c + k * (LK_XOFF + LK_T / 2 + 0.5)), sx(s, c + k * (LK_XOFF + LK_T / 2 + 2)), y, z, r * 1.6);
            cut(context, id + ("wh" ~ i), wa, cylX(context, id + ("wc" ~ i), sx(s, c + k * (LK_XOFF + LK_T / 2)), sx(s, c + k * (LK_XOFF + LK_T / 2 + 3)), y, z, r));
            washers = append(washers, wa);
            i += 1;
        }
    }
    return qUnion([qUnion(pins), qUnion(washers)]);
}

// 铲根铰接件（独立零件，不并进主体）：J12 铰耳 ×2 + 铰销、止推块 + 钢垫、J13 竖直锁销
function dropPlaceholders(context is Context, id is Id, s) returns map
{
    const c = P_stow_x;
    const y = P_j04_moving_y;
    const yf = y - PL_BACK + PL_T;                 // 竖板前面
    const zTop = P_zsh + P_sh_root_h;           // 铲根顶面
    const zh = zTop + PH_HINGE_DZ;                 // J12 铰心高
    const yh = yf + PH_LUG_L - 8;                  // J12 铰心 y
    var lugs = [];
    for (var k in [-1, 1])
    {
        const xa = c + k * PH_LUG_X0;
        const xb = c + k * (PH_LUG_X0 + PH_LUG_T);
        const plate = boxMM(context, id + ("lg" ~ (k + 1)), sx(s, xa), sx(s, xb), yf, yh, zh - 8, zh + 8);
        const eye = cylX(context, id + ("le" ~ (k + 1)), sx(s, xa), sx(s, xb), yh, zh, 8);
        const lug = qUnion([plate, eye]);
        join(context, id + ("lj" ~ (k + 1)), lug);
        cut(context, id + ("lhc" ~ (k + 1)), lug, cylX(context, id + ("lhh" ~ (k + 1)), sx(s, xa - k), sx(s, xb + k), yh, zh, J12_PIN_R));
        try silent { filletAt(context, id + ("lgf" ~ (k + 1)), lug, [[sx(s, (xa + xb) / 2), yf, zh - 8], [sx(s, (xa + xb) / 2), yf, zh + 8]], 3); }
        lugs = append(lugs, lug);
    }
    // J12 铰销：穿过铲根座两耳（外）和铲侧两耳（内），双剪；两端薄头
    const xe = PH_LUG_X0 + PH_LUG_T;
    const hpin = cylX(context, id + "hp", sx(s, c - xe), sx(s, c + xe), yh, zh, J12_PIN_R);
    const heads = qUnion([cylX(context, id + "hh0", sx(s, c - xe - 3), sx(s, c - xe), yh, zh, J12_PIN_R * 1.3),
        cylX(context, id + "hh1", sx(s, c + xe), sx(s, c + xe + 3), yh, zh, J12_PIN_R * 1.3)]);
    join(context, id + "hpj", qUnion([hpin, heads]));
    // 止推块：夹在两个铰心凸台之间（各留 1 mm）。座体（铝）+ 前面一块淬火钢垫 = 止推面
    const thr = boxMM(context, id + "thr", sx(s, c - PH_THR_W / 2), sx(s, c + PH_THR_W / 2), yf, y + DROP_FRONT - THR_PAD_T,
        P_j04d_z + BOSS_R + 1, P_j04c_z - BOSS_R - 1);
    try silent { filletAt(context, id + "thf", thr, [[sx(s, c - PH_THR_W / 2), y + DROP_FRONT - THR_PAD_T, (P_j04c_z + P_j04d_z) / 2], [sx(s, c + PH_THR_W / 2), y + DROP_FRONT - THR_PAD_T, (P_j04c_z + P_j04d_z) / 2]], 2); }
    const pad = boxMM(context, id + "tpad", sx(s, c - PH_THR_W / 2 + 4), sx(s, c + PH_THR_W / 2 - 4), y + DROP_FRONT - THR_PAD_T, y + DROP_FRONT,
        P_j04d_z + BOSS_R + 3, P_j04c_z - BOSS_R - 3);
    return { "lugs" : qUnion(lugs), "hpin" : qUnion([hpin, heads]), "thr" : thr, "pad" : pad };
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 drop", "Feature Type Description" : "T06: shovel root seat (four-bar follower, J12 hinge and thrust)" }
export const b2Drop = defineFeature(function(context is Context, id is Id, definition is map)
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
        const body = dropPlate(context, id + "plate", s);
        const pins = dropPins(context, id + "pins", s);
        const ph = dropPlaceholders(context, id + "ph", s);
                paint(context, pins, "B2_drop_pin" ~ t, C_DRIVE);
        join(context, id + "lgj", qUnion([body, ph.lugs]));      // D23：铰耳压低后和 C 铰凸台交叠，直接焊成一体
        paint(context, body, "B2_drop_body" ~ t, C_ALU);
        paint(context, ph.hpin, "B2_drop_J12_pin" ~ t, C_DRIVE);
        paint(context, ph.thr, "B2_drop_J12_thrust_seat" ~ t, C_BRACKET);
        paint(context, ph.pad, "B2_drop_J12_thrust_pad" ~ t, C_DRIVE);
        const ax = vector(s, 0, 0);
        connector(context, id + "mcC", body, "MC_J04c_drop" ~ t, v(s * P_stow_x, P_j04_moving_y, P_j04c_z), ax);
        connector(context, id + "mcD", body, "MC_J04d_drop" ~ t, v(s * P_stow_x, P_j04_moving_y, P_j04d_z), ax);
        // J12 铲折叠铰（临时位置，与 B2_shovel 的 MC_J12_shovel 同一点）：铰销轴线，轴沿 ±X
        connector(context, id + "mcJ12", body, "MC_J12_drop" ~ t, v(s * P_stow_x, P_j04_moving_y - PL_BACK + PL_T + PH_LUG_L - 8, P_zsh + P_sh_root_h + PH_HINGE_DZ), ax);
        if (definition.report)
        {
            printReport(context, id, "B2 drop" ~ t);
        }
    }, { left : false, report : false });
