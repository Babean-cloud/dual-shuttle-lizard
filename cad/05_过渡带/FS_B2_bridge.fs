FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// ============================================================================
// 模板。新建 cad/FS_<名>.fs 时整份复制，只改：文件头、PARAMS 键列表、假设常量、零件函数、特征。
// "配色" 和 "辅助函数" 两节不要改。规则见 CLAUDE.md 的 CAD 一节；刚体和连接器见 design/B2_骨架.md §2.1。
// ============================================================================

// B2_bridge：可拆卸过渡带（骨架 §2.4 的 T09，单件）= 铝框（侧梁 ×2 + 后端板 + 鼻口轴承块 ×2 + 落地轮架）+ 托板 + 闭合 PU 带环 + 张紧辊 + 尾部电动滚筒 + Ø12 鼻辊 + 鼻口轮 ×4 + 后端落地轮 ×2 + FPC 双耳 + 侧面短拖链。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向（面向墙右为 +），Y 朝墙，Z 向上。FS 里单位 mm。
// 零位姿态（暂定）：鼻口在行程中点 y = 0；带面从后端 (0, -br_L, fpc_z) 缓升到鼻口（高出甲板带面 br_lip）。鼻口行程见 CHECK"过渡带"表。
// J18：鼻口轮骑在甲板两侧开口朝外的 C 形导轨里（导轨/止挡归 T01）；侧梁立在带面上方、骑在导轨正上方（兼侧挡），轮子由吊板挂下。闭合带环：上带 + 6 mm 托板 + 回程带（D21，甲板尾端比 FPC 低 dk_tail_dz，重叠段离甲板 ≥ br_lip）。不建 FPC 实体。
// 细节遍 v1（10-16 深夜）：侧梁加第 5 只长圆减重孔 + 四角 R8 / 后端台阶 R10 / 上下长棱 R4；FPC 耳板与落地轮架板倒角；拖链外侧分节浅槽；滚筒两端凹槽；鼻口轮轮缘 R2、落地轮轮缘 R4。全部为倒圆 / 浅槽，包络不变。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_B2_bridge.fs
// <<PARAMS br_L br_w br_lip dk_w dk_y0 bm_y0 fpc_z zb_rcv bm_h dk_tail_dz
const P_br_L = 1200;   // br_L = 1.2 m
const P_br_w = 700;   // br_w = 0.7 m
const P_br_lip = 18;   // br_lip = 0.018 m
const P_dk_w = 620;   // dk_w = 0.62 m
const P_dk_y0 = -570;   // dk_y0 = -0.57 m
const P_bm_y0 = 670;   // bm_y0 = 0.67 m
const P_fpc_z = 204;   // fpc_z = 0.204 m
const P_zb_rcv = 140;   // zb_rcv = 0.14 m
const P_bm_h = 85;   // bm_h = 0.085 m
const P_dk_tail_dz = 15;   // dk_tail_dz = 0.015 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const DECK_CREST = 10;  // 假设：甲板头部（爬坎辊）带面高出横梁顶的量，与 check_b2.py / draw_b2.py 一致
const RL_W = 40;        // 假设：侧梁宽（沿 X）
const RL_UP = 50;       // 假设：侧梁高出带面（兼行李侧挡）
const RL_DEEP = 80;     // 假设：后端加深段的侧梁底低于带面（装尾滚筒、张紧辊、后端板）
const REAR_DEEP = 70;   // 后端加深段长度：加深 70 + 过渡 20 = 90 mm。鼻口最前时后端在 yn_max − br_L，离甲板尾端只有 110 mm，尾部所有零件都要在这 90 mm 里（留 20）
const HANG_T = 4;       // 假设：鼻口轮吊板厚（在导轨开口外 1 mm）
const DRUM_R = 25;      // 假设：尾部电动滚筒半径（Ø50，同铲主带滚筒）
const NOSE_R = 6;       // 鼻辊半径（Ø12，J18）
const BELT_T = 2;       // 假设：PU 带厚
const BED_LO = 8;       // 托板底低于带面（上带 2 + 托板 6）；侧梁浅段底边也在这里
const SNUB_R = 6;       // 假设：尾部张紧辊半径（Ø12）
const SNUB_Y = 70;      // 假设：张紧辊在后端之前（在加深段末端，永远不在甲板上方）
const NW_D = 40;        // 鼻口轮直径（Ø40 PU，J18）
const NW_W = 15;        // 假设：鼻口轮宽（沿 X）
const NW_X = 330;       // 鼻口轮中心 |x|（= B2_base 甲板 C 形导轨槽中心）
const NW_Y = 40;        // 10-18：鼻口轮每侧只留 1 只，轮心在鼻口后 40（原 −80 / −200 两只）。后端已用销挂在 FPC 上，鼻口一侧一个支点即可；
                        //   轮子靠前后，鼻口行程 −505 … +520 = 1025 ≥ 片距 + 0.2（原两只轮时机械行程会走到 +695，尾部加深段压到甲板）
const NW_DZ = 27;       // 鼻口轮中心低于甲板带面（= 上翼板 5 + 间隙 2 + 轮半径 20；B2_base 同值）
const FW_Y = 12;        // 假设：落地轮轴在后端之前（轮架挂在后端板下面）
const FW_D = 80;        // 假设：后端落地轮直径（底部落在 z = 0 地面）
const EAR_T = 12;       // 假设：FPC 双耳板厚
const EAR_HOLE = 20;    // FPC 销孔径（Ø20，J02）
const PH_J18_PIN = 30;  // 临时、非接口尺寸：鼻口快拆锁销占位块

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

const Y_REAR = -P_br_L;      // 后端 y（零位：鼻口放在行程中点 y = 0；行程见 CHECK"过渡带"表）
const Y_NOSE = 0;            // 鼻口 y（同上）
const XI = P_br_w / 2 - RL_W;   // 侧梁内侧面 |x|（= 带边；侧梁骑在甲板 C 形导轨正上方）
const BW = P_dk_w / 2;          // 带宽一半（= FPC 输送宽 / 2）

// 甲板带面高（与 B2_base dkTop 同一公式）：尾端 = FPC 辊面，线性升到横梁顶 + DECK_CREST
function deckTop(y)
{
    const za = P_fpc_z - P_dk_tail_dz;      // 甲板尾端比 FPC 辊面低 dk_tail_dz（D21）
    return za + (P_zb_rcv + P_bm_h + DECK_CREST - za) * (y - P_dk_y0) / (P_bm_y0 - P_dk_y0);
}

// 带面高度：后端 = FPC 辊面，线性升到鼻口 = 甲板带面 + br_lip（交接落差 18）
function zbAt(y)
{
    const zNose = deckTop(Y_NOSE) + P_br_lip;
    return P_fpc_z + (zNose - P_fpc_z) * (y - Y_REAR) / (Y_NOSE - Y_REAR);
}

// 侧梁（+X 侧，镜像出左侧）：立在带面上方的铝挡板梁（D21 修订），骑在甲板 C 形导轨正上方，兼作行李侧挡。
// 只在最后一段（永远在甲板尾端之后）往下加深，用来装尾滚筒、张紧辊和后端板。沿长度 4 个长圆减重孔；鼻口下面挂鼻辊轴承块
function sideBeam(context is Context, id is Id) returns Query
{
    const yr1 = Y_REAR + REAR_DEEP;
    const bm = polyPrism(context, id + "bm", yzPlane(XI),
        [[Y_REAR, zbAt(Y_REAR) - RL_DEEP], [yr1, zbAt(yr1) - RL_DEEP], [yr1 + 20, zbAt(yr1 + 20) - BED_LO], [Y_NOSE, zbAt(Y_NOSE) - BED_LO],
         [Y_NOSE, zbAt(Y_NOSE) + RL_UP], [Y_REAR, zbAt(Y_REAR) + RL_UP]],
        vector(1, 0, 0), RL_W);
    var tools = [];
    var k = 0;
    for (var yc in [-1130, -900, -700, -500, -300])
    {
        const zc = zbAt(yc) + RL_UP / 2;
        tools = append(tools, boxMM(context, id + ("sb" ~ k), XI - 1, XI + RL_W + 1, yc - 50, yc + 50, zc - 12, zc + 12));
        tools = append(tools, cylX(context, id + ("sa" ~ k), XI - 1, XI + RL_W + 1, yc - 50, zc, 12));
        tools = append(tools, cylX(context, id + ("sc" ~ k), XI - 1, XI + RL_W + 1, yc + 50, zc, 12));
        k += 1;
    }
    cut(context, id + "lt", bm, qUnion(tools));
    // 细节遍：四角 R8、后端台阶 R10、上下长棱 R4（全部 try silent，找不到棱不影响重建）
    try silent { filletAt(context, id + "cf", bm, [[XI + RL_W / 2, Y_REAR, zbAt(Y_REAR) + RL_UP], [XI + RL_W / 2, Y_REAR, zbAt(Y_REAR) - RL_DEEP],
        [XI + RL_W / 2, Y_NOSE, zbAt(Y_NOSE) + RL_UP], [XI + RL_W / 2, Y_NOSE, zbAt(Y_NOSE) - 2]], 8); }
    try silent { filletAt(context, id + "sf", bm, [[XI + RL_W / 2, Y_REAR + REAR_DEEP + 40, zbAt(Y_REAR + REAR_DEEP + 40) - 2]], 10); }
    try silent { filletAt(context, id + "tf", bm, [[XI, (Y_REAR + Y_NOSE) / 2, zbAt((Y_REAR + Y_NOSE) / 2) + RL_UP], [XI + RL_W, (Y_REAR + Y_NOSE) / 2, zbAt((Y_REAR + Y_NOSE) / 2) + RL_UP],
        [XI, Y_REAR + REAR_DEEP / 2, zbAt(Y_REAR + REAR_DEEP / 2) - RL_DEEP], [XI + RL_W, Y_REAR + REAR_DEEP / 2, zbAt(Y_REAR + REAR_DEEP / 2) - RL_DEEP]], 4); }
    // 鼻辊轴承块：挂在侧梁鼻口端下面，底面离甲板带面 1 mm
    const nb = boxMM(context, id + "nb", XI, XI + RL_W, Y_NOSE - 2 * NOSE_R - 6, Y_NOSE, zbAt(Y_NOSE) - P_br_lip + 1, zbAt(Y_NOSE) - 2);
    // 鼻口轮吊板（每侧 1 块）：在 C 形导轨开口外面从侧梁垂下，轮轴从槽口伸出插进吊板
    var hang = [];
    var j = 0;
    for (var ya in [-NW_Y])
    {
        hang = append(hang, boxMM(context, id + ("hg" ~ j), XI + RL_W - HANG_T, XI + RL_W, ya - 15, ya + 15, deckTop(ya) - NW_DZ - 12, zbAt(ya) - 2));
        j += 1;
    }
    const all = qUnion([bm, nb, qUnion(hang)]);
    join(context, id + "j", all);
    return all;
}
// 落地轮架板 ×4：从后端板 / 侧梁加深段底面下伸到落地轮轴
function floorBrackets(context is Context, id is Id) returns Query
{
    var ps = [];
    var xs = [225, 263, -237, -275];
    var k = 0;
    for (var xp in xs)
    {
        const pb = boxMM(context, id + ("p" ~ k), xp, xp + 12, Y_REAR, Y_REAR + 24, 40, zbAt(Y_REAR) - RL_DEEP);   // 顶面平贴后端板 / 侧梁加深段底面
        try silent { filletAt(context, id + ("pf" ~ k), pb, [[xp + 6, -1112, 40], [xp + 6, -1088, 40]], 6); }   // 细节遍：底角 R6
        cut(context, id + ("ph" ~ k), pb, cylX(context, id + ("pc" ~ k), xp - 1, xp + 13, Y_REAR + FW_Y, FW_D / 2, 6));   // 轮轴孔
        ps = append(ps, pb);
        k += 1;
    }
    return qUnion(ps);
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

// 闭合带环（PU 2 mm）：上带从尾滚筒顶到鼻辊顶（= 带面线），绕过鼻辊；回程带在托板下面平行走回，
// 到尾部张紧辊（在带环里、回程带上面）转向，斜下绕过尾滚筒。外轮廓减内轮廓，沿 X 拉伸
function band(context is Context, id is Id) returns Query
{
    const yd = Y_REAR + DRUM_R;                      // 与 drum() 同一位置
    const zd = zbAt(yd) - DRUM_R - BELT_T;
    const yn = Y_NOSE - NOSE_R;                      // 与 noseRoller() 同一位置
    const zn = zbAt(yn) - NOSE_R - BELT_T;
    const ys = Y_REAR + SNUB_Y;
    const zs = zbAt(ys) - BED_LO;                       // 张紧辊：底面 = 回程带内面（带面 − 14），回程带与上带平行
    const outer = polyPrism(context, id + "o", yzPlane(-BW), concatenateArrays([arcPts(yn, zn, NOSE_R + BELT_T, 90, -90, 8),
        [[ys, zs - SNUB_R - BELT_T]], arcPts(yd, zd, DRUM_R + BELT_T, -90, -270, 12)]), vector(1, 0, 0), 2 * BW);
    cut(context, id + "c", outer, polyPrism(context, id + "i", yzPlane(-BW - 1), concatenateArrays([arcPts(yn, zn, NOSE_R, 90, -90, 8),
        [[ys, zs - SNUB_R]], arcPts(yd, zd, DRUM_R, -90, -270, 12)]), vector(1, 0, 0), 2 * BW + 2));
    return outer;
}

// 托板（6 mm 铝板）：在带环里，上带下面；两边贴侧梁内侧面。从后端加深段之后一直到鼻辊前
function bed(context is Context, id is Id) returns Query
{
    const y0 = Y_REAR + SNUB_Y + SNUB_R + 2;          // 从张紧辊前面开始
    const y1 = Y_NOSE - 2 * NOSE_R - 2 * BELT_T - 4;
    return polyPrism(context, id, yzPlane(-XI), [[y0, zbAt(y0) - BED_LO], [y1, zbAt(y1) - BED_LO], [y1, zbAt(y1) - BELT_T], [y0, zbAt(y0) - BELT_T]],
        vector(1, 0, 0), 2 * XI);
}

// 尾部张紧辊（Ø12）：把回程带从尾滚筒底抬到托板下面的高度；轴头插进侧梁加深段
function snubRoller(context is Context, id is Id) returns Query
{
    const ys = Y_REAR + SNUB_Y;
    const zs = zbAt(ys) - BED_LO;
    const all = qUnion([cylX(context, id + "r", -BW, BW, ys, zs, SNUB_R), cylX(context, id + "a", -XI, XI, ys, zs, 3)]);
    join(context, id + "j", all);
    return all;
}
// 尾部电动滚筒（Ø50）+ 两端轴头（插进侧梁内侧面）
function drum(context is Context, id is Id) returns Query
{
    const yd = Y_REAR + DRUM_R;
    const zd = zbAt(yd) - DRUM_R - 2;
    const all = qUnion([cylX(context, id + "d", -BW, BW, yd, zd, DRUM_R), cylX(context, id + "a", -XI, XI, yd, zd, 8)]);
    join(context, id + "j", all);
    // 细节遍：两端浅凹槽（示意滚筒包胶，深 1 mm，包络不变）
    cut(context, id + "gc", all, qUnion([
        cylX(context, id + "g0", -BW + 14, -BW + 22, yd, zd, DRUM_R + 1),
        cylX(context, id + "g1", BW - 22, BW - 14, yd, zd, DRUM_R + 1)]));
    return all;
}

// 鼻口 Ø12 鼻辊（J18）+ 轴（两端进侧梁的轴承座）：辊底离甲板带面 1 mm
function noseRoller(context is Context, id is Id) returns Query
{
    const yn = Y_NOSE - NOSE_R;
    const zn = zbAt(yn) - NOSE_R - 2;
    const all = qUnion([cylX(context, id + "r", -BW, BW, yn, zn, NOSE_R), cylX(context, id + "a", -XI, XI, yn, zn, 3)]);
    join(context, id + "j", all);
    return all;
}

// 鼻口轮 ×2（Ø40 PU，每侧 1 只，10-18）：骑在甲板两侧开口朝外的 C 形导轨里（下翼板上滚、上翼板防脱），
// 轮心 |x| = NW_X，高 = 甲板带面 − NW_DZ；短轴从导轨开口伸出、插进侧梁外沿垂下的吊板
function noseWheels(context is Context, id is Id) returns Query
{
    const r = NW_D / 2;
    var ws = [];
    var k = 0;
    for (var ya in [-NW_Y])
    {
        const zc = deckTop(ya) - NW_DZ;
        for (var s in [-1, 1])
        {
            const wq = cylX(context, id + ("w" ~ k ~ (s + 1)), s * (NW_X - NW_W / 2), s * (NW_X + NW_W / 2), ya, zc, r);
            try silent { filletAt(context, id + ("wf" ~ k ~ (s + 1)), wq, [[s * (NW_X - NW_W / 2), ya, zc + r], [s * (NW_X + NW_W / 2), ya, zc + r]], 2); }   // 细节遍：轮缘 R2
            ws = append(ws, wq);
            ws = append(ws, cylX(context, id + ("a" ~ k ~ (s + 1)), s * (NW_X + NW_W / 2), s * (XI + RL_W - HANG_T), ya, zc, 5));
        }
        k += 1;
    }
    return qUnion(ws);
}

// 后端落地轮 ×2（Ø80）+ 轴：轮底落在地板 z = 0
function floorWheels(context is Context, id is Id) returns Query
{
    const r = FW_D / 2;
    var ws = [cylX(context, id + "ax", -278, 278, Y_REAR + FW_Y, r, 6)];   // 穿过内外两块轮架板
    ws = append(ws, cylX(context, id + "wl", 240, 260, Y_REAR + FW_Y, r, r));
    ws = append(ws, cylX(context, id + "wr", -260, -240, Y_REAR + FW_Y, r, r));
    // 细节遍：两只轮缘 R4（PU 轮倒角，不影响落地最低点 z = 0）
    try silent { filletAt(context, id + "wf", qUnion(ws), [[240, Y_REAR + FW_Y, 2 * r], [260, Y_REAR + FW_Y, 2 * r], [-240, Y_REAR + FW_Y, 2 * r], [-260, Y_REAR + FW_Y, 2 * r]], 4); }
    return qUnion(ws);
}

// 后端板：横跨两根侧梁加深段，把尾部封成闭合框；FPC 双耳焊在它背面
function rearPlate(context is Context, id is Id) returns Query
{
    return boxMM(context, id, -XI, XI, Y_REAR, Y_REAR + 8, zbAt(Y_REAR) - RL_DEEP, zbAt(Y_REAR) - 2 * DRUM_R - 6);
}

// FPC 拖曳双耳（J02）：两块耳板焊在后端板背面，开 Ø20 孔，孔心 z = 90（[U4] 销高）
function ears(context is Context, id is Id) returns Query
{
    var es = [];
    for (var s in [-1, 1])
    {
        const e = boxMM(context, id + ("e" ~ (s + 1)), 28 * s, (28 + EAR_T) * s, Y_REAR - 30, Y_REAR, 70, zbAt(Y_REAR) - RL_DEEP + 15);   // 背面贴后端板
        cut(context, id + ("hc" ~ (s + 1)), e, cylX(context, id + ("h" ~ (s + 1)), 26 * s, 42 * s, Y_REAR - 15, 90, EAR_HOLE / 2));
        // 细节遍：耳板四角 R4
        try silent { filletAt(context, id + ("ef" ~ (s + 1)), e, [[34 * s, Y_REAR - 30, 70], [34 * s, Y_REAR, 70]], 4); }
        es = append(es, e);
    }
    return qUnion(es);
}

// 侧面短拖链（48 V / CAN，示意为一段扁盒）
// 细节遍：外侧浅槽示意分节（不切断，仍一个零件；包络不变）
function chain(context is Context, id is Id) returns Query
{
    // 主体单独用子 id "bd"：qCreatedBy 是惰性查询，若主体建在函数根 id 上，
    // 后面建的浅槽刀具（id + "g0"…，是根 id 的子操作）会被算进 targets，
    // 刀具同时又是 targets → BOOLEAN_INVALID。建在子 id 上就不会互相污染。
    // 贴在左侧梁外侧面上，顺带面坡度斜走（侧梁在带面上方）
    const body = polyPrism(context, id + "bd", yzPlane(-P_br_w / 2 - 13), [[-1050, zbAt(-1050) + 8], [-600, zbAt(-600) + 8], [-600, zbAt(-600) + 34], [-1050, zbAt(-1050) + 34]], vector(1, 0, 0), 13);
    var gs = [];
    var k = 0;
    for (var yg in [-960, -870, -780, -690])
    {
        gs = append(gs, boxMM(context, id + ("g" ~ k), -P_br_w / 2 - 14, -P_br_w / 2 - 8, yg - 3, yg + 3, zbAt(yg) + 6, zbAt(yg) + 36));
        k += 1;
    }
    cut(context, id + "gc", body, qUnion(gs));
    return body;
}

// J18 快拆锁销：侧梁外面一个带拉环头的插销，插进侧梁和导轨端的销孔（示意外形）
function latchPh(context is Context, id is Id, s) returns Query
{
    const zc = zbAt(-140) + RL_UP / 2;   // 侧梁中部高度（侧梁在带面上方）
    const all = qUnion([cylX(context, id + "p", s * (P_br_w / 2), s * (P_br_w / 2 + 12), -140, zc, 5),
        cylX(context, id + "k", s * (P_br_w / 2 + 12), s * (P_br_w / 2 + 16), -140, zc, 9)]);
    join(context, id + "j", all);
    return all;
}

// ================================================================ 特征（一个特征 = 一根过渡带的全部零件；单件，无左右选项）

annotation { "Feature Type Name" : "B2 bridge", "Feature Type Description" : "T09 detachable bridge: frame, band, drum, nose roller, nose wheels, floor wheels, FPC ears" }
export const b2Bridge = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        // 勾上 = 在 FeatureScript 控制台打印零件名、包络盒和连接器名，检查完取消勾选
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const qSideR = sideBeam(context, id + "sideR");
        const qSideL = mirrorX(context, id + "sideL", qSideR);
        paint(context, qSideR, "B2_bridge_side_R", C_ALU);
        paint(context, qSideL, "B2_bridge_side_L", C_ALU);
        paint(context, floorBrackets(context, id + "fbk"), "B2_bridge_floor_brackets", C_ALU);
        paint(context, rearPlate(context, id + "rearPl"), "B2_bridge_rear_plate", C_ALU);
        paint(context, ears(context, id + "ears"), "B2_bridge_ears", C_ALU);

        paint(context, band(context, id + "band"), "B2_bridge_band", C_RUBBER);
        paint(context, bed(context, id + "bed"), "B2_bridge_bed", C_ALU);
        paint(context, snubRoller(context, id + "snub"), "B2_bridge_snub_roller", C_DRIVE);

        paint(context, drum(context, id + "drum"), "B2_bridge_drum", C_DRIVE);
        paint(context, noseRoller(context, id + "nose"), "B2_bridge_nose_roller", C_DRIVE);
        paint(context, noseWheels(context, id + "nw"), "B2_bridge_nose_wheels", C_DRIVE);
        paint(context, floorWheels(context, id + "fw"), "B2_bridge_floor_wheels", C_DRIVE);
        paint(context, chain(context, id + "chain"), "B2_bridge_chain", C_DRIVE);

        const qLatR = latchPh(context, id + "latR", 1);
        const qLatL = latchPh(context, id + "latL", -1);
        paint(context, qLatR, "B2_bridge_J18_latch_R", C_BRACKET);
        paint(context, qLatL, "B2_bridge_J18_latch_L", C_BRACKET);

        // J18 鼻口滑动：与 B2_base 的 MC_J18_base 同一点（原点，两件都按整机坐标建），轴沿 +Y；零位 = 鼻口在 y 0
        connector(context, id + "mcJ18", qSideR, "MC_J18_bridge", v(0, 0, 0), vector(0, 1, 0));
        // 10-18 J02 后端销（双耳孔心，轴沿 X）：装配里用 Revolute 挂到 FPC 最前一节的销上（或固定在世界的同一高度），过渡带只绕它转
        connector(context, id + "mcJ02", qSideR, "MC_J02_bridge", v(0, Y_REAR - 15, 90), vector(1, 0, 0));
        if (definition.report)
        {
            printReport(context, id, "B2 bridge");
        }
    }, { report : false });
