FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_cart：小车刚体（左右各一，Side 参数选侧）= 小车板 + 8 只导向轮（D18/D19）+ 横移伺服与小齿轮 + 四杆固定侧铰座 / 销 / 蜗轮电机 + 下位硬限位（吸附风机 10-16 已移到 B2_puller）。
// B2_骨架 §2.1 第 2 行、§2.2 J10 / J04a / J04b；运动副 J10 J11 J04。坐标同 B2_骨架 §0，单位 mm。零位：小车中心在 s×stow_x，四杆上位。
// 导向轮在横梁内凹槽里（见 FS_B2_lift.fs 的 beam()）：拉轮（竖轴）在顶槽顶住钩背，推轮（竖轴）压底槽后壁，承重轮（横轴）坐底槽下唇，防抬轮（横轴）在顶槽上唇下。
// 临时占位：J11 齿条还没在 B2_lift 画（暂定装在顶唇钩的前面，齿朝前），小齿轮位置按此暂定；四杆蜗轮电机、硬限位为方块外形。
// 履带净空：履带前端到 y = trk_y1、顶面 trk_h；小车板在履带顶以下只做 y ≥ trk_y1 + 5 的一段（挂四杆下铰）。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// <<PARAMS stow_x bm_y1 cart_y1 zb_rcv bm_h cf_rec cf_slot cf_D j10_z j04_fixed_y j04a_z j04b_z
//+ sc_w sc_d drp_pin pin_r trk_y1 trk_h
const P_stow_x = 250;   // stow_x = 0.25 m
const P_bm_y1 = 770;   // bm_y1 = 0.77 m
const P_cart_y1 = 820;   // cart_y1 = 0.82 m
const P_zb_rcv = 140;   // zb_rcv = 0.14 m
const P_bm_h = 85;   // bm_h = 0.085 m
const P_cf_rec = 42;   // cf_rec = 0.042 m
const P_cf_slot = 22;   // cf_slot = 0.022 m
const P_cf_D = 35;   // cf_D = 0.035 m
const P_j10_z = 182.5;   // j10_z = 0.1825 m
const P_j04_fixed_y = 820;   // j04_fixed_y = 0.82 m
const P_j04a_z = 130;   // j04a_z = 0.13 m
const P_j04b_z = 100;   // j04b_z = 0.1 m
const P_sc_w = 200;   // sc_w = 0.2 m
const P_sc_d = 50;   // sc_d = 0.05 m
const P_drp_pin = 12;   // drp_pin = 0.012 m
const P_pin_r = 24;   // pin_r = 0.024 m
const P_trk_y1 = 800;   // trk_y1 = 0.8 m
const P_trk_h = 120;   // trk_h = 0.12 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（mm）
const MM = millimeter;
const LIP_T = 6;        // 与 FS_B2_lift 一致：横梁凹槽上、下唇厚
const HOOK = 8;         // 与 FS_B2_lift 一致：顶唇前端钩高
const CF_W = 11;        // 假设：凸轮随动器滚轮宽（CF16 约 11）
const WHL_R = 10;       // 假设：承重轮 / 防抬轮半径（横轴，轴沿 Y）
const ROLL_DX = 60;     // 假设：拉轮、推轮离小车中心的 X 距离
const RUN_GAP = 2;      // 假设：小车板背面离横梁前面的运行间隙（只靠导轮受力，板不贴梁）
const RACK_T = 3;       // 同 B2_lift：齿条嵌入钩前面的深度（沿 Y，前面与钩面齐平）
const RACK_H = 6;       // 同 B2_lift：齿条高（沿 Z）
const LOAD_DX = 12;     // 假设：承重轮离小车中心（底槽，坐下唇）
const UP_DX = 32;       // 假设：防抬轮离小车中心（底槽，顶槽顶面）
const UP_R = 8;         // 假设：防抬轮半径
const FG_W = 20;        // 假设：L 形钢指板宽（沿 X）
const FG_T = 6;         // 假设：指板厚（顶槽钩下开口只有 14 mm）
const FG_IN = 20;       // 假设：指板插进小车板背面的深度
const GB_Z1 = 207;      // 假设：直角减速箱顶面高（小齿轮下面）
const MOT_L = 26;       // 假设：横移伺服机身长（沿 X，藏在板腔里；腔离拉轮指板槽留 4 mm 壁）
const LUG_DX = 80;      // 假设：四杆固定铰耳离小车中心的 X 距离（左右各一对）
const LUG_T = 12;       // 假设：铰耳厚（沿 X）
const R_PLATE = 6;      // 假设：小车板外棱圆角
const MOT_D = 30;       // 假设：横移伺服直径（藏在小车板腔里）
const LK_XOFF = 60;     // 与 FS_B2_link 一致（暂定）：连杆离小车中心的 X 距离；小车板在铰心处给连杆眼开避让槽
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
    // 连杆眼避让槽：两只铰心（A、B）处，x = c ± LK_XOFF，半径 16 的范围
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

// ================================================================ 零件函数（全部按 +X 侧写，sx() 换到所选一侧）

function sx(s, x)
{
    return s * x;
}

// 小车板（含两对四杆固定铰耳，焊成一件）。上部贴横梁前面（y bm_y1…cart_y1，z 履带顶 +5 到横梁顶）；
// 下部只在 y ≥ trk_y1 + 5 往下伸到下铰。开：小齿轮窝、两个减重孔、连杆眼避让槽、铰销孔
function plate(context is Context, id is Id, s) returns Query
{
    const c = P_stow_x;
    const x0 = c - P_sc_w / 2;
    const x1 = c + P_sc_w / 2;
    const z1 = P_zb_rcv + P_bm_h;
    const zTrk = P_trk_h + 5;
    const yLo = P_trk_y1 + 5;
    const y = P_j04_fixed_y;
    var bodies = [boxMM(context, id + "up", sx(s, x0), sx(s, x1), P_bm_y1 + RUN_GAP, P_cart_y1, zTrk, z1),
                  boxMM(context, id + "lo", sx(s, x0 + 10), sx(s, x1 - 10), yLo, P_cart_y1, P_j04b_z - 20, zTrk + 1)];
    // 铰耳：x = c ± LUG_DX，A、B 两个高度，耳眼伸出板前面
    for (var k in [-1, 1])
    {
        for (var p in [["A", P_j04a_z], ["B", P_j04b_z]])
        {
            const xl = c + k * LUG_DX;
            bodies = append(bodies, cylX(context, id + ("eye" ~ p[0] ~ (k + 1)), sx(s, xl - LUG_T / 2), sx(s, xl + LUG_T / 2), y, p[1], 12));
        }
    }
    const body = qUnion(bodies);
    join(context, id + "j", body);
    var tools = [boxMM(context, id + "pk", sx(s, c - P_pin_r - 4), sx(s, c + P_pin_r + 4), P_bm_y1 - 1, P_bm_y1 + 2 * P_pin_r + 4, z1 - LIP_T - HOOK - 2, z1 + 1)];
    for (var k in [-1, 1])
    {
        if (k > 0)
        {
            // A 铰轴线在板前面上：沿全宽开一道半圆让位槽，给 B2_link 的驱动轴（间隙 0.5）
            tools = append(tools, cylX(context, id + "ag", sx(s, x0 - 1), sx(s, x1 + 1), y, P_j04a_z, P_drp_pin / 2 + 0.5));
        }
        for (var p in [["A", P_j04a_z], ["B", P_j04b_z]])
        {
            // 连杆眼避让槽（连杆在 x = c ± LK_XOFF）
            tools = append(tools, boxMM(context, id + ("nt" ~ p[0] ~ (k + 1)), sx(s, c + k * LK_XOFF - 8), sx(s, c + k * LK_XOFF + 8), y - 17, P_cart_y1 + 13, p[1] - 17, p[1] + 17));
            // 铰销孔（穿过铰耳和避让槽）
            tools = append(tools, cylX(context, id + ("ph" ~ p[0] ~ (k + 1)), sx(s, c + k * LK_XOFF - 10 * k), sx(s, c + k * (LUG_DX + LUG_T)), y, p[1], P_drp_pin / 2 + 0.5));
        }
    }
    cut(context, id + "c", body, qUnion(tools));
    // 细节：下段中间一个长圆减重孔；外棱倒圆（没把握的都包 try silent）
    const zl = (P_j04b_z + zTrk) / 2 + 5;
    cut(context, id + "lo2", body, qUnion([boxMM(context, id + "lob", sx(s, c - 18), sx(s, c + 18), yLo - 1, P_cart_y1 + 1, zl - 9, zl + 9),
        cylY(context, id + "loa", sx(s, c - 18), yLo - 1, P_cart_y1 + 1, zl, 9), cylY(context, id + "loc", sx(s, c + 18), yLo - 1, P_cart_y1 + 1, zl, 9)]));
    var ei = 0;
    for (var e in [[x0, P_cart_y1], [x1, P_cart_y1], [x0, P_bm_y1 + RUN_GAP], [x1, P_bm_y1 + RUN_GAP]])
    {
        try silent { filletAt(context, id + ("fv" ~ ei), body, [[sx(s, e[0]), e[1], (zTrk + z1) / 2 + 20]], R_PLATE); }
        ei += 1;
    }
    try silent { filletAt(context, id + "ft", body, [[sx(s, c + 75), P_cart_y1, z1], [sx(s, c - 75), P_cart_y1, z1]], 3); }
    return body;
}

// 导向轮组（10-16 细化）。拉轮 ×2：顶槽里，滚轮坐在 L 形钢指板上，往前顶钢钩背面；推轮 ×2：底槽里，挂在指板下面，往后压槽后壁。
// 指板从槽口伸进去（顶槽走钩子下面 14 mm 的开口），后端插进小车板背面的槽里螺接；螺柱拧进指板（一只带偏心套调预紧）。
// 承重轮 ×2 + 防抬轮 ×2：都在底槽里，横轴、悬臂轴插进小车板 —— 承重轮坐在下唇上，防抬轮顶住底槽顶面（横梁箱体底面）。
// 顶槽不放横轴轮：钢钩挡住开口，横轴穿不过去。返回 { cams, tabs（指板 + 轮轴）, wheels }
function guideWheels(context is Context, id is Id, s) returns map
{
    const c = P_stow_x;
    const z0 = P_zb_rcv;
    const z1 = P_zb_rcv + P_bm_h;
    const yr = P_bm_y1 - P_cf_rec;
    const r = P_cf_D / 2;
    const yP = P_bm_y1 + RUN_GAP;                       // 小车板背面
    const zTopLo = z1 - LIP_T - P_cf_slot;              // 顶槽底（197）
    const zBotHi = z0 + LIP_T + P_cf_slot;              // 底槽顶（168）
    const yW = P_bm_y1 - LIP_T - r - 0.5;               // 竖轴轮中心 y（拉轮贴钩背、推轮贴槽后壁）
    var cams = [];
    var tabs = [];
    var whls = [];
    for (var k in [-1, 1])
    {
        const xr = c + k * ROLL_DX;
        // 拉轮：指板 z 198..204，滚轮在上面 z 205..216
        const fA = boxMM(context, id + ("fa" ~ (k + 1)), sx(s, xr - FG_W / 2), sx(s, xr + FG_W / 2), yW - 14, yP + FG_IN, zTopLo + 1, zTopLo + 1 + FG_T);
        try silent { filletAt(context, id + ("faf" ~ (k + 1)), fA, [[sx(s, xr - FG_W / 2), yW - 14, zTopLo + 1 + FG_T / 2], [sx(s, xr + FG_W / 2), yW - 14, zTopLo + 1 + FG_T / 2]], 4); }
        cut(context, id + ("fah" ~ (k + 1)), fA, cylZ(context, id + ("fac" ~ (k + 1)), sx(s, xr), yW, zTopLo, zTopLo + 2 + FG_T, 4));
        const za0 = zTopLo + 2 + FG_T;
        const pull = qUnion([cylZ(context, id + ("pull" ~ (k + 1)), sx(s, xr), yW, za0, za0 + CF_W, r),
            cylZ(context, id + ("ps" ~ (k + 1)), sx(s, xr), yW, zTopLo + 1, za0, 4)]);
        join(context, id + ("pj" ~ (k + 1)), pull);
        // 推轮：指板 z 161..167（底槽顶下 1），滚轮挂在下面 z 149..160
        const fB = boxMM(context, id + ("fb" ~ (k + 1)), sx(s, xr - FG_W / 2), sx(s, xr + FG_W / 2), yW - 14, yP + FG_IN, zBotHi - 1 - FG_T, zBotHi - 1);
        try silent { filletAt(context, id + ("fbf" ~ (k + 1)), fB, [[sx(s, xr - FG_W / 2), yW - 14, zBotHi - 1 - FG_T / 2], [sx(s, xr + FG_W / 2), yW - 14, zBotHi - 1 - FG_T / 2]], 4); }
        cut(context, id + ("fbh" ~ (k + 1)), fB, cylZ(context, id + ("fbc" ~ (k + 1)), sx(s, xr), yW, zBotHi - 2 - FG_T, zBotHi, 4));
        const zb1 = zBotHi - 2 - FG_T;
        const push = qUnion([cylZ(context, id + ("push" ~ (k + 1)), sx(s, xr), yW, zb1 - CF_W, zb1, r),
            cylZ(context, id + ("qs" ~ (k + 1)), sx(s, xr), yW, zb1, zBotHi - 1, 4)]);
        join(context, id + ("qj" ~ (k + 1)), push);
        cams = append(cams, pull);
        cams = append(cams, push);
        tabs = append(tabs, fA);
        tabs = append(tabs, fB);
        // 承重轮（坐在下唇上）、防抬轮（顶住底槽顶面），横轴悬臂插进小车板
        const xl = c + k * LOAD_DX;
        const xu = c + k * UP_DX;
        whls = append(whls, cylY(context, id + ("wt" ~ (k + 1)), sx(s, xl), yr + 4, yr + 16, z0 + LIP_T + WHL_R, WHL_R));
        whls = append(whls, cylY(context, id + ("wa" ~ (k + 1)), sx(s, xu), yr + 4, yr + 16, zBotHi - UP_R, UP_R));
        tabs = append(tabs, cylY(context, id + ("at" ~ (k + 1)), sx(s, xl), yr + 16, yP + FG_IN, z0 + LIP_T + WHL_R, 4));
        tabs = append(tabs, cylY(context, id + ("aa" ~ (k + 1)), sx(s, xu), yr + 16, yP + FG_IN, zBotHi - UP_R, 4));
    }
    return { "cams" : qUnion(cams), "tabs" : qUnion(tabs), "wheels" : qUnion(whls) };
}

// 横移传动（J11，10-16 细化）：伺服 + 直角减速箱藏在小车板里的腔中，正在小齿轮下面；输出轴竖直向上接小齿轮。
// 什么都不高出横梁顶（行李从这里滑上铲）。小齿轮从前面咬钢钩上铣出的齿
function drive(context is Context, id is Id, s) returns Query
{
    const c = P_stow_x;
    const z1 = P_zb_rcv + P_bm_h;
    const zg = z1 - LIP_T - HOOK / 2;
    const yg = P_bm_y1 + P_pin_r + 0.5;
    const gear = cylZ(context, id + "g", sx(s, c), yg, zg - RACK_H / 2, zg + RACK_H / 2, P_pin_r);
    const shaft = cylZ(context, id + "sh", sx(s, c), yg, GB_Z1, zg - RACK_H / 2, 4);
    const gb = boxMM(context, id + "gb", sx(s, c - 16), sx(s, c + 16), yg - 16, yg + 16, GB_Z1 - 32, GB_Z1);
    const mot = cylX(context, id + "m", sx(s, c + 16), sx(s, c + 16 + MOT_L), yg, GB_Z1 - 16, MOT_D / 2);
    const cap = cylX(context, id + "mc", sx(s, c + 16 + MOT_L), sx(s, c + 18 + MOT_L), yg, GB_Z1 - 16, MOT_D / 2 - 3);
    const all = qUnion([gear, shaft, gb, mot, cap]);
    join(context, id + "j", all);
    try silent { filletAt(context, id + "gbf", all, [[sx(s, c - 16), yg - 16, GB_Z1 - 16], [sx(s, c - 16), yg + 16, GB_Z1 - 16]], 3); }
    return all;
}

// 小车板上给导向轮指板、轮轴、传动腔开的槽和孔（在 plate 之后切）
function plateCuts(context is Context, id is Id, pl is Query, s)
{
    const c = P_stow_x;
    const z0 = P_zb_rcv;
    const z1 = P_zb_rcv + P_bm_h;
    const yP = P_bm_y1 + RUN_GAP;
    const zTopLo = z1 - LIP_T - P_cf_slot;
    const zBotHi = z0 + LIP_T + P_cf_slot;
    const yg = P_bm_y1 + P_pin_r + 0.5;
    var tools = [boxMM(context, id + "cav", sx(s, c - 20), sx(s, c + 18 + MOT_L + 2), yg - 18, P_cart_y1 + 1, GB_Z1 - 34, GB_Z1 + 2),
        cylZ(context, id + "shh", sx(s, c), yg, GB_Z1 - 1, z1 + 1, 5)];
    for (var k in [-1, 1])
    {
        const xr = c + k * ROLL_DX;
        tools = append(tools, boxMM(context, id + ("sa" ~ (k + 1)), sx(s, xr - FG_W / 2 - 0.5), sx(s, xr + FG_W / 2 + 0.5), yP - 1, yP + FG_IN, zTopLo + 0.5, zTopLo + 1.5 + FG_T));
        tools = append(tools, boxMM(context, id + ("sb" ~ (k + 1)), sx(s, xr - FG_W / 2 - 0.5), sx(s, xr + FG_W / 2 + 0.5), yP - 1, yP + FG_IN, zBotHi - 1.5 - FG_T, zBotHi - 0.5));
        tools = append(tools, cylY(context, id + ("ha" ~ (k + 1)), sx(s, c + k * LOAD_DX), yP - 1, yP + FG_IN, z0 + LIP_T + WHL_R, 4.5));
        tools = append(tools, cylY(context, id + ("hb" ~ (k + 1)), sx(s, c + k * UP_DX), yP - 1, yP + FG_IN, zBotHi - UP_R, 4.5));
    }
    cut(context, id + "c", pl, qUnion(tools));
}
// 四杆固定侧附件：四根短销（A、B 各两侧）、蜗轮减速电机（与 A 同轴，装在小车板外侧面外）、下位硬限位块
function fourBarParts(context is Context, id is Id, s) returns map
{
    const c = P_stow_x;
    const y = P_j04_fixed_y;
    var pins = [];
    for (var p in [["B", P_j04b_z]])   // A 铰无小车侧销：B2_link 驱动轴穿过 A 铰耳（耳孔装轴承）
    {
        for (var k in [-1, 1])            // 每侧一根短销：穿过连杆眼和铰耳，不穿小车板中段
        {
            pins = append(pins, cylX(context, id + ("pin" ~ p[0] ~ (k + 1)), sx(s, c + k * (LK_XOFF - 8)), sx(s, c + k * (LUG_DX + LUG_T / 2 + 4)), y, p[1], P_drp_pin / 2));
        }
    }
    const gm0 = cylX(context, id + "gm", sx(s, c + P_sc_w / 2 + 1), sx(s, c + P_sc_w / 2 + 55), y, P_j04a_z, 20);   // 与 A 铰同轴（空心轴蜗轮减速电机，套在驱动轴端）
    // 细节：安装法兰（贴小车外侧面）+ 后端盖 + 接线盒
    const gmF = cylX(context, id + "gmf", sx(s, c + P_sc_w / 2 + 1), sx(s, c + P_sc_w / 2 + 7), y, P_j04a_z, 24);
    const gmC = cylX(context, id + "gmc", sx(s, c + P_sc_w / 2 + 55), sx(s, c + P_sc_w / 2 + 61), y, P_j04a_z, 15);
    const gmB = boxMM(context, id + "gmb", sx(s, c + P_sc_w / 2 + 20), sx(s, c + P_sc_w / 2 + 40), y - 8, y + 8, P_j04a_z + 19, P_j04a_z + 28);
    const gm = qUnion([gm0, gmF, gmC, gmB]);
    join(context, id + "gmj", gm);
    // 下位硬限位：钢座 + 橡胶垫（下连杆转到下位时压在垫上）
    const stop = boxMM(context, id + "stop", sx(s, c - 20), sx(s, c + 20), y, y + 12, P_j04b_z - 30, P_j04b_z - 21);
    const pad = boxMM(context, id + "spad", sx(s, c - 18), sx(s, c + 18), y + 1, y + 11, P_j04b_z - 21, P_j04b_z - 18);
    return { "pins" : qUnion(pins), "motor" : gm, "stop" : stop, "pad" : pad };
}



// ================================================================ 特征

export enum CartSide
{
    annotation { "Name" : "Right (+X)" }
    R,
    annotation { "Name" : "Left (-X)" }
    L
}

annotation { "Feature Type Name" : "B2 cart", "Feature Type Description" : "B2 cart body: plate with four-bar lugs, guide wheels, drive, four-bar parts" }
export const b2Cart = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Side" }
        definition.side is CartSide;
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const s = (definition.side == CartSide.R) ? 1 : -1;
        const t = (definition.side == CartSide.R) ? "_R" : "_L";
        const pl = plate(context, id + "plate", s);
        plateCuts(context, id + "plc", pl, s);
        paint(context, pl, "B2_cart_plate" ~ t, C_ALU);
        const g = guideWheels(context, id + "gw", s);
        paint(context, g.cams, "B2_cart_cam_followers" ~ t, C_DRIVE);
        paint(context, g.wheels, "B2_cart_support_wheels" ~ t, C_DRIVE);
        paint(context, g.tabs, "B2_cart_wheel_brackets" ~ t, C_BRACKET);
        paint(context, drive(context, id + "drv", s), "B2_cart_drive" ~ t, C_DRIVE);
        const f = fourBarParts(context, id + "fb", s);
        paint(context, f.pins, "B2_cart_fourbar_pins" ~ t, C_BRACKET);
        paint(context, f.motor, "B2_cart_fourbar_motor" ~ t, C_DRIVE);
        paint(context, f.stop, "B2_cart_fourbar_stop" ~ t, C_BRACKET);
        paint(context, f.pad, "B2_cart_fourbar_stop_pad" ~ t, C_DRIVE);

        const ax = vector(s, 0, 0);
        connector(context, id + "mcJ10", pl, "MC_J10_cart" ~ t, v(s * P_stow_x, P_bm_y1, P_j10_z), ax);
        connector(context, id + "mcJ04a", pl, "MC_J04a_cart" ~ t, v(s * P_stow_x, P_j04_fixed_y, P_j04a_z), ax);
        connector(context, id + "mcJ04b", pl, "MC_J04b_cart" ~ t, v(s * P_stow_x, P_j04_fixed_y, P_j04b_z), ax);

        if (definition.report)
        {
            printReport(context, id, "B2 cart" ~ t);
        }
    }, { side : CartSide.R, report : false });
