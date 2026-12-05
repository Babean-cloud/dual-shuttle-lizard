FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// ============================================================================
// 模板。新建 cad/FS_<名>.fs 时整份复制，只改：文件头、PARAMS 键列表、假设常量、零件函数、特征。
// "配色" 和 "辅助函数" 两节不要改。规则见 CLAUDE.md 的 CAD 一节；刚体和连接器见 design/B2_骨架.md §2.1。
// ============================================================================

// B2_link：铲根平行四杆的**上连杆组**（骨架 §2.4 的 T04）：同一只铲左右两根上连杆 + 组内横向连接件 + 随上杆转动的驱动轴占位。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向（面向墙右为 +），Y 朝墙，Z 向上。FS 里单位 mm。
// 零位姿态：四杆上位 +45°（铲底 = 横梁底 zb_rcv）；连接器原点在小车中线 ±stow_x。
// 铰心坐标全部来自 design/params.py 派生量 j04_*（两侧共用，不自行推算）：J04a = 上固定端（连小车），J04c = 上活动端（连铲根座）。
// 不属于本刚体：下连杆组（T05）、小车铰座与下位硬限位（T03）、铲根座和 J12 止推块（T06）、皮带铲（T07）。
// 当前是“主体先画、接口方块占位、不冻结基准”阶段（[D17]）：横向间距、驱动轴对接端、销轴支承都还是占位。
// 细节遍 v2（10-16 晚）：连杆改弧面腰身（两侧各切一只 R60 大圆，弧面过渡，弃用直线棱）+ 腰部 Ø12 减重孔 ×2 +
//   四条长棱 R2 + 孔口 R1；横撑为 Ø20×2 圆管。全部为倒圆/挖孔，外侧平面全部保留，零件包络不变。
//   注：v1 的 R2 倒圆取点落在收窄后的腰身外面，实际一直静默失败（整杆无圆角），v2 已修正取点顺序。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_B2_link.fs
// <<PARAMS stow_x j04_fixed_y j04_moving_y j04a_z j04c_z drp_pin sc_w
const P_stow_x = 250;   // stow_x = 0.25 m
const P_j04_fixed_y = 820;   // j04_fixed_y = 0.82 m
const P_j04_moving_y = 905;   // j04_moving_y = 0.905 m
const P_j04a_z = 130;   // j04a_z = 0.13 m
const P_j04c_z = 215;   // j04c_z = 0.215 m
const P_drp_pin = 12;   // drp_pin = 0.012 m
const P_sc_w = 200;   // sc_w = 0.2 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const LK_T = 10;      // 假设：连杆厚（沿 X = 销轴方向）；CHECK 按 10×25 铝扁杆核验
const LK_W = 25;      // 假设：连杆宽（四杆平面内），两端全圆 R = LK_W / 2
const LK_XOFF = 60;   // 假设：一组两根连杆对小车中线的横向偏距（待整合确定，不是正式接口尺寸）
const LBR = 10;       // 假设：横撑圆管半径（Ø20 × 2）
const LK_WAIST = 10;    // 假设：连杆腰身最窄处半宽（两端 LK_W / 2 = 12.5 包住 Ø12 销孔）
const LK_WAIST_R = 60;  // 假设：腰身凹弧半径（两侧各切一只 R60 大圆；v1 用直线棱收腰，观感差已弃用）
const LK_HOLE_R = 6;    // 假设：腰身减重孔半径（Ø12，沿销轴方向穿透）
const LK_HOLE_OFF = 13; // 假设：两只减重孔对称跨在腰中央，孔心离杆中央 13
const LUG_DX = 80;    // 同 B2_cart：小车 A 铰耳离小车中线（驱动轴穿过它，耳孔装轴承）
const LUG_T = 12;     // 同 B2_cart：铰耳厚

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

// 一根上连杆：局部原点 = 固定铰心（y = j04_fixed_y，z = j04a_z），局部 z 沿铰心连线（零位 +45°），局部 x = 销轴方向。
// 外形：LK_T 厚 × LK_W 宽的铝扁杆，两端以铰心为圆心的全圆头 + 两端 Ødrp_pin 销孔（孔心 = J04a / J04c 铰心）。
// 造型（细节遍 v2）：先按直杆倒四条长棱 R2（此时棱边一定存在），再从两侧各切一只 R60 大圆收出弧面腰身，
// 腰部开两只 Ø12 减重孔、孔口 R1。腰身最窄净截面 ≈ 10.8 × 10 → ≈ 43 MPa（许用 100，余量 ×2.3）。
function linkBar(context is Context, id is Id, cs is CoordSystem, len) returns Query
{
    const t = LK_T / 2;
    const w = LK_W / 2;
    const wc = len / 2;                                    // 腰身 / 减重孔对称中心
    // 主体：直扁杆 + 两端全圆头（先直后弯，长棱倒圆才找得到棱）
    const bar = polyPrism(context, id + "bx", yzPlane(-t), [[-w, 0], [w, 0], [w, len], [-w, len]], vector(1, 0, 0), LK_T);
    const all = qUnion([bar, cylX(context, id + "e0", -t, t, 0, 0, w), cylX(context, id + "e1", -t, t, 0, len, w)]);
    join(context, id + "j", all);
    // 细节：四条长棱 R2
    try silent { filletAt(context, id + "bf", all, [[t, w, wc], [t, -w, wc], [-t, w, wc], [-t, -w, wc]], 2); }
    // 细节：弧面收腰 —— 两侧各切一只 R = LK_WAIST_R 的大圆，腰身是凹弧面（不再是直线棱）
    cut(context, id + "wf", all, qUnion([
        cylX(context, id + "wf0", -t - 1, t + 1, LK_WAIST_R + LK_WAIST, wc, LK_WAIST_R),
        cylX(context, id + "wf1", -t - 1, t + 1, -(LK_WAIST_R + LK_WAIST), wc, LK_WAIST_R)]));
    // 销孔：孔心 = 两端铰心
    cut(context, id + "h", all, qUnion([cylX(context, id + "h0", -t - 1, t + 1, 0, 0, P_drp_pin / 2), cylX(context, id + "h1", -t - 1, t + 1, 0, len, P_drp_pin / 2)]));
    // 细节：腰身两只 Ø12 减重孔，对称跨在腰最细处（孔净截面 ≈ 10.8 × 10，≈ 43 MPa）
    cut(context, id + "lh", all, qUnion([
        cylX(context, id + "lh0", -t - 1, t + 1, 0, wc - LK_HOLE_OFF, LK_HOLE_R),
        cylX(context, id + "lh1", -t - 1, t + 1, 0, wc + LK_HOLE_OFF, LK_HOLE_R)]));
    // 细节：销孔与减重孔孔口 R1 倒圆
    try silent
    {
        filletAt(context, id + "hr", all, [[t, P_drp_pin / 2, 0], [-t, P_drp_pin / 2, 0], [t, P_drp_pin / 2, len], [-t, P_drp_pin / 2, len],
                                           [t, LK_HOLE_R, wc - LK_HOLE_OFF], [-t, LK_HOLE_R, wc - LK_HOLE_OFF],
                                           [t, LK_HOLE_R, wc + LK_HOLE_OFF], [-t, LK_HOLE_R, wc + LK_HOLE_OFF]], 1);
    }
    place(context, id + "pl", all, cs);
    return all;
}

// 左件：镜像到 −X，再删掉右侧临时实体（左右件不能留在同一个刚体里）。
// 注意：必须紧跟零件的创建操作调用（同一父 id 的操作要连续，见特征里的注释）
function mirrorAndDrop(context is Context, id is Id, q is Query) returns Query
{
    // q 是 qCreatedBy(id) 这类"惰性"查询，会把随后建在 id + "m" 下的镜像件也算进去；
    // 先求值成固定实体，删右件时才不会把左件一起删掉
    const q0 = qUnion(evaluateQuery(context, q));
    const mq = mirrorX(context, id + "m", q0);
    opDeleteBodies(context, id + "d", { "entities" : q0 });
    return mq;
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 link", "Feature Type Description" : "T04: upper link pair of the shovel-root four-bar" }
export const b2Link = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        // 勾上 = 生成左件（−X）；不勾 = 右件（+X）。一个 Part Studio 只加一次，左右不能同时存在
        annotation { "Name" : "Left side", "Default" : false }
        definition.left is boolean;
        // 勾上 = 在 FeatureScript 控制台打印零件名、包络盒和连接器名，检查完取消勾选
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        // 左件：每个零件"创建后立刻镜像并删右"。opPattern 要求同一父 id 的操作在历史里连续，
        // 所以不能先把四个零件全建完再统一镜像（会被 ...out 的操作隔开而报 non-contiguous）。
        const inX = P_stow_x - LK_XOFF;
        const outX = P_stow_x + LK_XOFF;
        const dyy = P_j04_moving_y - P_j04_fixed_y;
        const dzz = P_j04c_z - P_j04a_z;
        const len = sqrt(dyy * dyy + dzz * dzz);      // 上连杆铰心距（= drp_l）
        const ax = vector(1, 0, 0);
        const dir = vector(0, dyy / len, dzz / len);
        var qIn = linkBar(context, id + "in", frame(inX, P_j04_fixed_y, P_j04a_z, ax, dir), len);
        if (definition.left) { qIn = mirrorAndDrop(context, id + "inL", qIn); }
        var qOut = linkBar(context, id + "out", frame(outX, P_j04_fixed_y, P_j04a_z, ax, dir), len);
        if (definition.left) { qOut = mirrorAndDrop(context, id + "outL", qOut); }
        // 横向连接件（Ø20×2 圆管横撑；只连本组两根上连杆，不跨到下连杆）
        // 横撑：Ø20 圆管（壁厚 2），两端焊在本组两根连杆的内侧面上。方管斜 45° 时对角伸出 14 mm、离铲根座竖板只剩约 1 mm，圆管任何角度只伸出 10 mm
        var qBr = cylX(context, id + "br", LK_T / 2, 2 * LK_XOFF - LK_T / 2, 0, len / 2, LBR);
        cut(context, id + "brh", qBr, cylX(context, id + "brc", LK_T / 2 - 1, 2 * LK_XOFF - LK_T / 2 + 1, 0, len / 2, LBR - 2));
        place(context, id + "brp", qBr, frame(inX, P_j04_fixed_y, P_j04a_z, ax, dir));
        if (definition.left) { qBr = mirrorAndDrop(context, id + "brL", qBr); }
        // 驱动轴占位：沿 J04a 铰轴、随上杆转动（蜗轮电机装在小车上，轴端对接待定）
        // 驱动轴：内端穿出小车内侧铰耳，外端伸到小车外侧面（= 蜗轮电机端面，空心轴套在这里）
        var qSh = cylX(context, id + "sh", P_stow_x - LUG_DX - LUG_T / 2, P_stow_x + P_sc_w / 2, P_j04_fixed_y, P_j04a_z, P_drp_pin / 2);
        if (definition.left) { qSh = mirrorAndDrop(context, id + "shL", qSh); }

        const sfx = definition.left ? "_L" : "_R";
        const sgn = definition.left ? -1 : 1;
        paint(context, qIn, "B2_link_inner" ~ sfx, C_ALU);
        paint(context, qOut, "B2_link_outer" ~ sfx, C_ALU);
        paint(context, qBr, "B2_link_brace" ~ sfx, C_ALU);
        paint(context, qSh, "B2_link_shaft" ~ sfx, C_DRIVE);
        // J04 上固定端（连小车）和上活动端（连铲根座）：原点在小车中线 ±stow_x，轴沿 ±X（局部 x 轴自动取 +Y）
        connector(context, id + "mcA", qSh, "MC_J04a_link" ~ sfx, v(sgn * P_stow_x, P_j04_fixed_y, P_j04a_z), vector(sgn, 0, 0));
        connector(context, id + "mcC", qIn, "MC_J04c_link" ~ sfx, v(sgn * P_stow_x, P_j04_moving_y, P_j04c_z), vector(sgn, 0, 0));

        if (definition.report)
        {
            printReport(context, id, "B2 link");
        }
    }, { left : false, report : false });
