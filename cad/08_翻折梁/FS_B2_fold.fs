FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_fold：翻折梁刚体（骨架 §2.4 的 T08，左右各一，Left side 选侧）= 短箱梁（截面同主横梁，带 D19 两道凹槽）
//   + J09 中间铰筒（与 B2_lift 两节铰筒交错，铰销属于 lift）+ 下缘承压钢垫 + 翻折推杆活动端叉座。B2_运动副 J09。
// 铰轴在主梁端部上缘，立起后翻折段伸出主梁端一个梁高（bm_h），核验已按此算门宽和转向。
// 坐标同 B2_骨架 §0；FS 里单位 mm。零位：翻折段水平展开（接在主梁 ±bm_L/2 外面，留 1 mm）。
// 铰轴 J09 沿 Y，在主梁端部上缘（与 B2_lift 的 MC_J09_lift 同一点）。翻起时绕它向上转 90°。
// 不属于本刚体：主横梁及其固定侧铰座（B2_lift）、推杆筒体和活塞杆。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS bm_L bm_d bm_h bm_t bm_y0 cf_rec cf_slot zb_rcv fold_L j09_y j09_z pin_d
const P_bm_L = 1500;   // bm_L = 1.5 m
const P_bm_d = 100;   // bm_d = 0.1 m
const P_bm_h = 85;   // bm_h = 0.085 m
const P_bm_t = 5;   // bm_t = 0.005 m
const P_bm_y0 = 670;   // bm_y0 = 0.67 m
const P_cf_rec = 42;   // cf_rec = 0.042 m
const P_cf_slot = 22;   // cf_slot = 0.022 m
const P_zb_rcv = 140;   // zb_rcv = 0.14 m
const P_fold_L = 310;   // fold_L = 0.31 m
const P_j09_y = 720;   // j09_y = 0.72 m
const P_j09_z = 225;   // j09_z = 0.225 m
const P_pin_d = 12;   // pin_d = 0.012 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const LIP_T = 6;        // 同 B2_lift：凹槽唇厚
const HOOK = 8;         // 同 B2_lift：顶槽钩高
const GAP = 1;          // 翻折段端面离主梁端面
const RACK_T = 3;       // 同 B2_lift：J11 齿条嵌入深度
const RACK_H = 6;       // 同 B2_lift：齿条高
const KN_R = 11;        // 假设：J09 铰筒外半径（销 Ø12 外留 5 mm 壁；三节交错：lift 外两节、fold 中间一节）
const KF0 = -30;        // 假设：fold 中间铰筒 y 范围（相对 j09_y）。三节都在凹槽后面的箱体段（y < bm_y1 - cf_rec），不进小车拉轮的顶槽
const KF1 = -10;
const KL0 = -48;        // 同 B2_lift：lift 后铰筒 y 范围
const KL1 = -32;
const KL2 = -8;         // 同 B2_lift：lift 前铰筒 y 范围
const KL3 = 6;
const KN_PIN = P_pin_d / 2;      // J09 铰销半径（参数 pin_d，销属于 B2_lift）
const ROD_X = 1000;     // 假设：翻折推杆活动端销心 |X|（B2_lift 固定端在 715；放平 290 → 立起 373，行程 83）
const ROD_Z = 128;      // 假设：推杆两端销心高（横梁底下 12 mm，零位 zb_rcv）
const ROD_GAP = 14;     // 假设：叉座两耳间隙
const ROD_LUG_T = 6;    // 假设：叉座耳厚
const PH_PAD_T = 6;     // 临时、非接口尺寸：下缘承压块厚（沿 X）
const PH_PAD_H = 20;    // 临时、非接口尺寸：承压块高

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

// 短箱梁：截面同 B2_lift.beam()，沿 X 拉伸；端部承压块位置先挖一个窝
function foldBeam(context is Context, id is Id, s) returns Query
{
    const xa = P_bm_L / 2 + GAP;
    const xb = P_bm_L / 2 + P_fold_L;
    const y0 = P_bm_y0;
    const y1 = P_bm_y0 + P_bm_d;
    const yr = y1 - P_cf_rec;
    const z0 = P_zb_rcv;
    const z1 = P_zb_rcv + P_bm_h;
    const zt0 = z1 - LIP_T - P_cf_slot;
    const zb1 = z0 + LIP_T + P_cf_slot;
    const body = polyPrism(context, id + "prof", yzPlane(min(sx(s, xa), sx(s, xb))),
        [[y0, z0], [y1, z0], [y1, z0 + LIP_T], [yr, z0 + LIP_T], [yr, zb1], [y1, zb1],
         [y1, zt0], [yr, zt0], [yr, z1 - LIP_T], [y1 - LIP_T, z1 - LIP_T], [y1 - LIP_T, z1 - LIP_T - HOOK],
         [y1, z1 - LIP_T - HOOK], [y1, z1], [y0, z1]],
        vector(1, 0, 0), xb - xa);
    cut(context, id + "cav", body, qUnion([
        boxMM(context, id + "cavB", sx(s, xa + PH_PAD_T + P_bm_t), sx(s, xb - P_bm_t), y0 + P_bm_t, yr - P_bm_t, z0 + P_bm_t, z1 - P_bm_t),
        boxMM(context, id + "padW", sx(s, xa - 1), sx(s, xa + PH_PAD_T), y0 + 4, yr - 4, z0 + 2, z0 + 2 + PH_PAD_H)]));
    // 细节：背面 3 个减重圆孔（露出空心箱体）+ 外端三条棱倒圆
    var lh = [];
    var n = 0;
    for (var xx in [xa + 90, xa + 170, xa + 250])
    {
        lh = append(lh, cylY(context, id + ("lh" ~ n), sx(s, xx), y0 - 1, y0 + P_bm_t + 1, (z0 + z1) / 2, 18));
        n += 1;
    }
    cut(context, id + "lhc", body, qUnion(lh));
    try silent { filletAt(context, id + "fe", body, [[sx(s, xb), y0, (z0 + z1) / 2], [sx(s, xb), (y0 + yr) / 2, z1], [sx(s, xb), (y0 + yr) / 2, z0]], 4); }
    return body;
}

// J11 齿条（翻折段这一段，与主梁齿条在接缝处对齐；接缝定位靠承压面锥销）
function foldRack(context is Context, id is Id, bm is Query, s) returns Query
{
    const zg = P_zb_rcv + P_bm_h - LIP_T - HOOK / 2;
    const y1 = P_bm_y0 + P_bm_d;
    const xa = sx(s, P_bm_L / 2 + GAP);
    const xb = sx(s, P_bm_L / 2 + P_fold_L);
    cut(context, id + "slot", bm, boxMM(context, id + "sb", xa, xb, y1 - RACK_T, y1 + 1, zg - RACK_H / 2, zg + RACK_H / 2));
    return boxMM(context, id + "r", xa, xb, y1 - RACK_T, y1, zg - RACK_H / 2, zg + RACK_H / 2);
}
// J09 铰接件：中间一节铰筒（并在翻折梁上，套在铰销上）、下缘承压钢垫、推杆活动端叉座
// 铰筒与 B2_lift 两节铰筒交错（y 见 KF*/KL* 常量，全部在顶槽后面）；铰销属于 B2_lift
function foldPlaceholders(context is Context, id is Id, s) returns map
{
    const xh = P_bm_L / 2;
    const xa = xh + GAP;
    const zh = P_j09_z;
    const yr = P_bm_y0 + P_bm_d - P_cf_rec;
    // 铰筒：轴心在 J09，半径 KN_R；中心孔 = 铰销
    const kn = cylY(context, id + "kn", sx(s, xh), P_j09_y + KF0, P_j09_y + KF1, zh, KN_R);
    // 承压钢垫：填在端部窝里，放平时压在主梁端面上
    const pad = boxMM(context, id + "pad", sx(s, xa), sx(s, xa + PH_PAD_T), P_bm_y0 + 4, yr - 4, P_zb_rcv + 2, P_zb_rcv + 2 + PH_PAD_H);
    // 推杆活动端叉座（梁底，销轴沿 Y）
    var rod = [];
    for (var k in [-1, 1])
    {
        const ya = P_j09_y + k * ROD_GAP / 2;
        const yb = P_j09_y + k * (ROD_GAP / 2 + ROD_LUG_T);
        const ear = qUnion([boxMM(context, id + ("rd" ~ (k + 1)), sx(s, ROD_X - 10), sx(s, ROD_X + 10), ya, yb, ROD_Z, P_zb_rcv),
            cylY(context, id + ("re" ~ (k + 1)), sx(s, ROD_X), ya, yb, ROD_Z, 10)]);
        join(context, id + ("rj" ~ (k + 1)), ear);
        cut(context, id + ("rh" ~ (k + 1)), ear, cylY(context, id + ("rc" ~ (k + 1)), sx(s, ROD_X), ya - k, yb + k, ROD_Z, 4));
        rod = append(rod, ear);
    }
    return { "kn" : kn, "pad" : pad, "rod" : qUnion(rod) };
}
// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 fold", "Feature Type Description" : "T08: folding beam end (flat pose), J09 hinge placeholders" }
export const b2Fold = defineFeature(function(context is Context, id is Id, definition is map)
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
        const bm = foldBeam(context, id + "beam", s);
        const ph = foldPlaceholders(context, id + "ph", s);
        // 铰筒并进梁体；再挖出 lift 两节铰筒的让位槽和铰销孔
        join(context, id + "knj", qUnion([bm, ph.kn]));
        cut(context, id + "knc", bm, qUnion([
            boxMM(context, id + "nt0", sx(s, P_bm_L / 2 - 9), sx(s, P_bm_L / 2 + KN_R + 1), P_j09_y + KL0 - 1, P_j09_y + KL1 + 1, P_j09_z - KN_R - 1, P_j09_z + KN_R + 1),
            boxMM(context, id + "nt1", sx(s, P_bm_L / 2 - 9), sx(s, P_bm_L / 2 + KN_R + 1), P_j09_y + KL2 - 1, P_j09_y + KL3 + 1, P_j09_z - KN_R - 1, P_j09_z + KN_R + 1),
            cylY(context, id + "kb", sx(s, P_bm_L / 2), P_j09_y + KF0 - 1, P_j09_y + KF1 + 1, P_j09_z, KN_PIN)]));
        paint(context, foldRack(context, id + "rack", bm, s), "B2_fold_J11_rack" ~ t, C_DRIVE);
        paint(context, bm, "B2_fold_beam" ~ t, C_FRAME);
        paint(context, ph.pad, "B2_fold_J09_bearing_pad" ~ t, C_BRACKET);
        paint(context, ph.rod, "B2_fold_rod_clevis" ~ t, C_BRACKET);
        // J09 铰轴：与 MC_J09_lift_R/L 同一点，轴沿 Y
        connector(context, id + "mcJ09", bm, "MC_J09_fold" ~ t, v(s * P_bm_L / 2, P_j09_y, P_j09_z), vector(0, 1, 0));
        if (definition.report)
        {
            printReport(context, id, "B2 fold" ~ t);
        }
    }, { left : false, report : false });
