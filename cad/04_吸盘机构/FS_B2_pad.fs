FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// ============================================================================
// 模板。新建 cad/FS_<名>.fs 时整份复制，只改：文件头、PARAMS 键列表、假设常量、零件函数、特征。
// "配色" 和 "辅助函数" 两节不要改。规则见 CLAUDE.md 的 CAD 一节；刚体和连接器见 design/B2_骨架.md §2.1。
// ============================================================================

// B2_pad：吸盘刚体（骨架 §2.4 的 T12，左右各一，Left side 选侧）= 铝背板 + EPDM 泡沫密封圈 + 外缘橡胶摩擦圈 + 背面球头（被动钩 D24 已取消） / 软管口占位。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向（面向墙右为 +），Y 朝墙，Z 向上。FS 里单位 mm。
// 零位姿态：停放（10-16 改）—— 球心在摆臂末端球窝，吸盘法线朝铲中心（右 −X / 左 +X）；建模时先按工作位（铲中线、法线 +Y）建再整体转过去；
// 实际停放姿态以后在球副（J17）里调整，位置不算接口。
// 不属于本刚体：摆臂与风机（T11 / T03）。J17 连接器为临时坐标。
// 10-16 细化：背板圆角 + 背面加强筋 + 正面抽气腔 + 抽气孔；泡沫圈、摩擦圈倒圆；折弯钢板被动钩（不再和摩擦圈重叠）；
//   球头（球 + 颈 + 法兰，与 T11 球窝同半径）；倒刺抽气接头 + 负压传感器口。
// 细节遍 v2（10-16 晚，观感）：背板背面外缘整圈 R4 + 抽气腔四角 R2；泡沫圈前缘外圈 R4 / 内圈 R3；
//   摩擦圈前缘外圈 R4 / 内圈 R2、背面外缘 R3；被动钩折角 R4 / 内折角 R3；导入楔内竖棱 R6。全部为倒圆，包络不变。
//   注：全部倒圆包 try silent；若 Onshape 里看不到某个圆角，说明该圈棱边没找全，发报告回来查。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_B2_pad.fs
// <<PARAMS pad_w pad_h pad_d stow_x sh_y0 zsh sh_t pad_z sh_w arm_off
const P_pad_w = 220;   // pad_w = 0.22 m
const P_pad_h = 150;   // pad_h = 0.15 m
const P_pad_d = 50;   // pad_d = 0.05 m
const P_stow_x = 250;   // stow_x = 0.25 m
const P_sh_y0 = 905;   // sh_y0 = 0.905 m
const P_zsh = 170;   // zsh = 0.17 m
const P_sh_t = 35;   // sh_t = 0.035 m
const P_pad_z = 130;   // pad_z = 0.13 m
const P_sh_w = 460;   // sh_w = 0.46 m
const P_arm_off = 50;   // arm_off = 0.05 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const BD = 25;        // 假设：铝背板厚（pad_d = 背板 + 泡沫）
const FM = 25;        // 泡沫层厚（参数表：25、可压缩 40%）
const FD = 8;         // 假设：摩擦圈带宽（最外圈）
const FF = 22;        // 假设：泡沫密封圈带宽
const HK_W = 36;      // 假设：被动钩宽
const HK_T = 12;      // 假设：被动钩板厚
const HK_L = 30;      // 假设：钩指下伸长度
const PH_BALL = 20;   // （已不用，原球头占位块半边长）
const CORNER_R = 15;  // 假设：背板 / 摩擦圈外角圆角
const RIB_X = 35;     // （已不用）
const RIB_Z = 42;     // 假设：横向加强筋离中心高（摆臂方管半高 15 + 球窝 / 余量）
const BALL_OFF = 20;  // 球心在背板后面的距离（10-16 由 14 加到 20：停放时背板离摆臂方管 5 mm）
const RIB_H = 10;     // 假设：加强筋高（向 −Y）
const PLEN_D = 3;     // 假设：正面抽气腔深
const HOSE_DX = 70;   // 假设：抽气接头离中心（x）
const HOSE_DZ = -25;  // 假设：抽气接头离中心（z），在抽气腔范围内
const PORT_R = 6;     // 假设：抽气孔半径
const BALL_R = 10;    // 假设：球头半径（T11 球窝同值）
const NECK_R = 5;     // 假设：球头颈半径（T11 同值）
const LI_W = 18;      // 假设：导入斜边楔条宽（沿 X）
const PAD_Y0 = 210;   // 暂定：背板后表面在铲后缘之前 PAD_Y0（零位示意，不算接口）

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

// ================================================================ 零件函数（全部按 +X 侧写；左件在特征里镜像）

// 零位（暂定）：吸盘面朝 +Y，中心放在铲中线工作位
const X_PAD = P_stow_x;                        // 铲中线（工作位，建模用）
const X_PIV_ARM = P_stow_x + P_sh_w / 2 + P_arm_off;   // 同 T11：摆臂转轴 x
const Y_PIV_ARM = P_sh_y0 + 110;               // 同 T11：转轴 y（PARK_OFF）
const ARM_L_ARM = X_PIV_ARM - P_stow_x;        // 同 T11：臂长
const ARM_BALL = 18;                           // 同 T11：球心在方管末端之外（PH_BALL）
const Y_BACK = P_sh_y0 + PAD_Y0;               // 背板后表面 y
const Z_PAD = P_zsh + P_sh_t + P_pad_z;     // 吸盘中心 = 铲面 + pad_z
const PW = P_pad_w / 2;
const PHH = P_pad_h / 2;

// 竖向棱（沿 Y 的棱）中点：矩形 x0..x1 × z0..z1、y = ym 处的 4 个角
function yEdges(x0, x1, z0, z1, ym) returns array
{
    return [[x0, ym, z0], [x1, ym, z0], [x0, ym, z1], [x1, ym, z1]];
}

// 圆角矩形（XZ 面内、四角半径 cr）在 y 平面上一圈外缘棱的中点：4 条直边 + 4 段圆角弧。
// 给背板 / 泡沫圈 / 摩擦圈的前后缘整圈倒圆用；点必须落在棱边上，否则 filletAt 找不到
function loopPts(x0, x1, z0, z1, cr, y) returns array
{
    const c = cr * 0.7071;
    const xm = (x0 + x1) / 2;
    const zm = (z0 + z1) / 2;
    return [[xm, y, z1], [xm, y, z0], [x0, y, zm], [x1, y, zm],
            [x1 - cr + c, y, z1 - cr + c], [x0 + cr - c, y, z1 - cr + c],
            [x0 + cr - c, y, z0 + cr - c], [x1 - cr + c, y, z0 + cr - c]];
}

// 铝背板：四角 R 圆角；正面（朝 +Y）在泡沫圈以内铣 3 mm 深的抽气腔，腔中心一个抽气孔通到背面；
//   背面两条竖向加强筋（避开中心球头座和右下软管口）；背面外缘整圈 R4、抽气腔四竖角 R2
function padBack(context is Context, id is Id) returns Query
{
    const b = boxMM(context, id + "bx", X_PAD - PW, X_PAD + PW, Y_BACK, Y_BACK + BD, Z_PAD - PHH, Z_PAD + PHH);
    try silent
    {
        filletAt(context, id + "fc", b, yEdges(X_PAD - PW, X_PAD + PW, Z_PAD - PHH, Z_PAD + PHH, Y_BACK + BD / 2), CORNER_R);
    }
    var ribs = [];
    for (var k in [-1, 1])
    {
        // 10-16：加强筋改为横向（沿吸盘宽度），放在 z = 中心 ± RIB_Z：停放时摆臂方管（中心高度 ± 15）从两条筋中间穿过，不再穿模
        ribs = append(ribs, boxMM(context, id + ("rb" ~ (k + 1)), X_PAD - PW + 14, X_PAD + PW - 14, Y_BACK - RIB_H, Y_BACK, Z_PAD + k * RIB_Z - 3, Z_PAD + k * RIB_Z + 3));
    }
    const xi = PW - FD - FF;                 // 泡沫圈内侧
    const zi = PHH - FD - FF;
    const yf = Y_BACK + BD;
    const all = qUnion(append(ribs, b));
    join(context, id + "rj", all);
    cut(context, id + "pc", all, qUnion([
        boxMM(context, id + "pk", X_PAD - xi + 2, X_PAD + xi - 2, yf - PLEN_D, yf + 1, Z_PAD - zi + 2, Z_PAD + zi - 2),
        cylY(context, id + "ph", X_PAD + HOSE_DX, Y_BACK - 1, yf, Z_PAD + HOSE_DZ, PORT_R)]));
    // 10-17 泡沫压缩限位柱 ×4：立在抽气腔底的四角，高出背板正面 = 泡沫厚 × 60%（泡沫最多压缩 40%，再压就由柱子顶住行李）
    var posts = [];
    var pi = 0;
    for (var cx in [-1, 1])
    {
        for (var cz in [-1, 1])
        {
            posts = append(posts, cylY(context, id + ("ps" ~ pi), X_PAD + cx * (xi - 14), yf - PLEN_D - 1, yf + FM * 0.6, Z_PAD + cz * (zi - 8), 5));   // 让开抽气孔（离孔边 ≥ 1.5）和腔壁
            pi += 1;
        }
    }
    const body = qUnion(append(posts, all));     // 并完以后幸存的实体可能挂在任一只柱子的 id 下，后面一律用这个合并查询
    join(context, id + "psj", body);
    // 细节：背面外缘整圈 R4（最外平面保留，包络不变）
    try silent { filletAt(context, id + "rim", body, loopPts(X_PAD - PW, X_PAD + PW, Z_PAD - PHH, Z_PAD + PHH, CORNER_R, Y_BACK), 4); }
    // 细节：抽气腔四竖角 R2
    try silent
    {
        filletAt(context, id + "pkc", body, [[X_PAD - xi + 2, yf - PLEN_D / 2, Z_PAD - zi + 2], [X_PAD + xi - 2, yf - PLEN_D / 2, Z_PAD - zi + 2],
                                            [X_PAD - xi + 2, yf - PLEN_D / 2, Z_PAD + zi - 2], [X_PAD + xi - 2, yf - PLEN_D / 2, Z_PAD + zi - 2]], 2);
    }
    return body;
}

// EPDM 闭孔泡沫密封圈（整圈，截面 25 厚；吸住后和行李一起平移、不受剪）；内外角倒圆
function padFoam(context is Context, id is Id) returns Query
{
    const y0 = Y_BACK + BD;
    const outer = boxMM(context, id + "o", X_PAD - PW + FD, X_PAD + PW - FD, y0, y0 + FM, Z_PAD - PHH + FD, Z_PAD + PHH - FD);
    const inner = boxMM(context, id + "i", X_PAD - PW + FD + FF, X_PAD + PW - FD - FF, y0 - 1, y0 + FM + 1, Z_PAD - PHH + FD + FF, Z_PAD + PHH - FD - FF);
    cut(context, id + "c", outer, inner);
    try silent
    {
        filletAt(context, id + "fo", outer, yEdges(X_PAD - PW + FD, X_PAD + PW - FD, Z_PAD - PHH + FD, Z_PAD + PHH - FD, y0 + FM / 2), CORNER_R - FD);
    }
    try silent
    {
        filletAt(context, id + "fi", outer, yEdges(X_PAD - PW + FD + FF, X_PAD + PW - FD - FF, Z_PAD - PHH + FD + FF, Z_PAD + PHH - FD - FF, y0 + FM / 2), 6);
    }
    // 细节：泡沫前缘（工作面一侧）外圈 R4 / 内圈 R3（模压泡沫观感；前表面留平、包络不变）
    const yo = y0 + FM;
    try silent { filletAt(context, id + "ro", outer, loopPts(X_PAD - PW + FD, X_PAD + PW - FD, Z_PAD - PHH + FD, Z_PAD + PHH - FD, CORNER_R - FD, yo), 4); }
    try silent { filletAt(context, id + "ri", outer, loopPts(X_PAD - PW + FD + FF, X_PAD + PW - FD - FF, Z_PAD - PHH + FD + FF, Z_PAD + PHH - FD - FF, 6, yo), 3); }
    return outer;
}

// 外缘橡胶摩擦圈（承受和吸盘面平行的力，比泡沫层略凸 2 mm）；外角与背板同圆角；内外缘全周倒圆
function padFriction(context is Context, id is Id) returns Query
{
    const y0 = Y_BACK + BD;
    const outer = boxMM(context, id + "o", X_PAD - PW, X_PAD + PW, y0, y0 + FM + 2, Z_PAD - PHH, Z_PAD + PHH);
    const inner = boxMM(context, id + "i", X_PAD - PW + FD, X_PAD + PW - FD, y0 - 1, y0 + FM + 3, Z_PAD - PHH + FD, Z_PAD + PHH - FD);
    cut(context, id + "c", outer, inner);
    try silent
    {
        filletAt(context, id + "fo", outer, yEdges(X_PAD - PW, X_PAD + PW, Z_PAD - PHH, Z_PAD + PHH, y0 + FM / 2), CORNER_R);
    }
    try silent
    {
        filletAt(context, id + "fi", outer, yEdges(X_PAD - PW + FD, X_PAD + PW - FD, Z_PAD - PHH + FD, Z_PAD + PHH - FD, y0 + FM / 2), CORNER_R - FD);
    }
    // 细节：前缘外圈 R4 / 内圈 R2 + 背面外缘 R3（模压橡胶观感；前、后表面留平，包络不变）
    const yo = y0 + FM + 2;
    try silent { filletAt(context, id + "ro", outer, loopPts(X_PAD - PW, X_PAD + PW, Z_PAD - PHH, Z_PAD + PHH, CORNER_R, yo), 4); }
    try silent { filletAt(context, id + "ri", outer, loopPts(X_PAD - PW + FD, X_PAD + PW - FD, Z_PAD - PHH + FD, Z_PAD + PHH - FD, CORNER_R - FD, yo), 2); }
    try silent { filletAt(context, id + "bk", outer, loopPts(X_PAD - PW, X_PAD + PW, Z_PAD - PHH, Z_PAD + PHH, CORNER_R, y0), 3); }
    return outer;
}

// 被动钩（吸盘上沿、朝下）：看到外露提手时先挂提手再拉。
// 侧视（YZ）为一条折弯钢板：压在背板顶面上 → 向前伸过摩擦圈 → 下折成钩指，钩尖往回勾。
//   钩指离摩擦圈前面 1 mm，钩尖停在泡沫面之前，和吸盘其他零件都不重叠
function padHook(context is Context, id is Id) returns Query
{
    const x0 = X_PAD - HK_W / 2;
    const yf = Y_BACK + P_pad_d;               // 泡沫面
    const yr = yf + 3;                         // 钩指后面（摩擦圈比泡沫凸 2 mm，再留 1 mm）
    const zt = Z_PAD + PHH;                    // 背板顶
    const all = polyPrism(context, id + "pf", yzPlane(x0),
        [[Y_BACK, zt + HK_T / 2], [yr + HK_T * 0.7, zt + HK_T / 2], [yr + HK_T * 0.7, zt - HK_L], [yf + 1, zt - HK_L - 4],
         [yr, zt - HK_L + 4], [yr, zt], [Y_BACK, zt]], vector(1, 0, 0), HK_W);
    try silent
    {
        filletAt(context, id + "f", all, [[x0 + HK_W / 2, yr + HK_T * 0.7, zt + HK_T / 2]], 4);
    }
    // 细节：外下折角 R4、钩指内折角 R3（钩尖顶点是包络极点，不动）
    try silent { filletAt(context, id + "f2", all, [[x0 + HK_W / 2, yr + HK_T * 0.7, zt - HK_L]], 4); }
    try silent { filletAt(context, id + "f3", all, [[x0 + HK_W / 2, yr, zt - HK_L + 4]], 3); }
    return all;
}

// 导入斜边（UHMW 楔条，贴在吸盘 +X 侧）：停放朝内时这一侧转到 −Y，正对从甲板越梁进来的行李；
//   包的侧边顺着斜面把吸盘推开（球铰弹性让位），不会顶住
function padLeadIn(context is Context, id is Id) returns Query
{
    const x0 = X_PAD + PW;
    const all = polyPrism(context, id, xyPlane(Z_PAD - PHH + 8),
        [[x0, Y_BACK], [x0 + LI_W, Y_BACK], [x0, Y_BACK + P_pad_d + 2]], vector(0, 0, 1), P_pad_h - 16);
    // 细节：贴背板一侧的竖棱 R6；外端尖角是包络极点（x = 378 / y = 1152），不倒圆，保持基准可比
    try silent { filletAt(context, id + "f", all, [[x0, Y_BACK, Z_PAD]], 6); }
    return all;
}

// J17 球头：背板中心伸出一根颈，端部是球（与 T11 球窝同半径）；颈根部带一圈法兰
function ballPh(context is Context, id is Id) returns Query
{
    const yc = Y_BACK - BALL_OFF;                     // 球心 = 连接器 MC_J17_pad
    const neck = cylY(context, id + "nk", X_PAD, yc, Y_BACK, Z_PAD, NECK_R);
    const fl = cylY(context, id + "fl", X_PAD, Y_BACK - 3, Y_BACK, Z_PAD, NECK_R + 7);
    opSphere(context, id + "sp", { "center" : v(X_PAD, yc, Z_PAD), "radius" : BALL_R * MM });
    const all = qUnion([neck, fl, qCreatedBy(id + "sp", EntityType.BODY)]);
    join(context, id + "j", all);
    return all;
}

// 抽气接头：背面倒刺接头（接软管到拖车上的风机，T10），旁边一只负压传感器口
function hosePh(context is Context, id is Id) returns Query
{
    const x = X_PAD + HOSE_DX;
    const z = Z_PAD + HOSE_DZ;
    const base = cylY(context, id + "b", x, Y_BACK - 6, Y_BACK, z, PORT_R + 5);
    const barb = cylY(context, id + "s", x, Y_BACK - 26, Y_BACK - 6, z, PORT_R + 2);
    fCone(context, id + "r", { "bottomCenter" : v(x, Y_BACK - 26, z), "topCenter" : v(x, Y_BACK - 20, z), "bottomRadius" : (PORT_R + 2) * MM, "topRadius" : (PORT_R + 4) * MM });
    const sens = cylY(context, id + "sn", x - 22, Y_BACK - 10, Y_BACK, z, 4);
    const all = qUnion([base, barb, qCreatedBy(id + "r", EntityType.BODY)]);
    join(context, id + "j", all);
    cut(context, id + "c", all, cylY(context, id + "bo", x, Y_BACK - 27, Y_BACK + 1, z, PORT_R));
    return qUnion([all, sens]);
}

// 左件：镜像到 −X，再删掉右侧临时实体。镜像块 id 用新名字（backL 等），保持每个父 id 的操作连续
function mirrorAndDrop(context is Context, id is Id, q is Query) returns Query
{
    const mq = mirrorX(context, id + "m", q);
    opDeleteBodies(context, id + "d", { "entities" : q });
    return mq;
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 pad", "Feature Type Description" : "T12 suction pad: back plate, foam seal, friction ring, passive hook, PH ball and hose ports" }
export const b2Pad = defineFeature(function(context is Context, id is Id, definition is map)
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
        // 全部零件先按 +X（右侧）建；左件在最后统一镜像并删掉右侧临时实体
        var qBack = padBack(context, id + "back");
        var qFoam = padFoam(context, id + "foam");
        var qFric = padFriction(context, id + "fric");
        var qBall = ballPh(context, id + "ball");
        var qHose = hosePh(context, id + "hose");
        if (definition.left)
        {
            qBack = mirrorAndDrop(context, id + "backL", qBack);
            qFoam = mirrorAndDrop(context, id + "foamL", qFoam);
            qFric = mirrorAndDrop(context, id + "fricL", qFric);
            qBall = mirrorAndDrop(context, id + "ballL", qBall);
            qHose = mirrorAndDrop(context, id + "hoseL", qHose);
        }
        const sfx = definition.left ? "_L" : "_R";
        paint(context, qBack, "B2_pad_back" ~ sfx, C_ALU);
        paint(context, qFoam, "B2_pad_foam" ~ sfx, C_RUBBER);
        paint(context, qFric, "B2_pad_friction" ~ sfx, C_RUBBER);
        paint(context, qBall, "B2_pad_J17_ball" ~ sfx, C_BRACKET);
        paint(context, qHose, "B2_pad_hose_port" ~ sfx, C_BRACKET);
        // J17 球铰：背面球头中心
        const sgn = definition.left ? -1 : 1;
        // 零位改为**停放姿态**（10-16，与 T11 摆臂同一零位）：上面按工作位（铲中线、法线 +Y）建好，再整体绕球心转 90°（法线朝铲中心：
        // 右件 −X、左件 +X），把球心平移到摆臂末端球窝中心。连接器与 MC_J17_arm 同点同向：装配里平时配 Fastened，演示贴合斜面时换 Ball
        const ballW = v(sgn * X_PAD, Y_BACK - BALL_OFF, Z_PAD);
        const ballP = v(sgn * X_PIV_ARM, Y_PIV_ARM - ARM_L_ARM - ARM_BALL, Z_PAD);
        const allQ = qUnion([qBack, qFoam, qFric, qBall, qHose]);   // 10-16：被动钩（硬物顶住行李、破坏密封）和导入斜条（转到停放位后朝向错了）取消
        opTransform(context, id + "park", { "bodies" : allQ, "transform" : transform(ballP - ballW) * rotationAround(line(ballW, vector(0, 0, 1)), sgn * 90 * degree) });
        connector(context, id + "mcJ17", qBall, "MC_J17_pad" ~ sfx, ballP, vector(0, 1, 0));

        if (definition.report)
        {
            printReport(context, id, "B2 pad");
        }
    }, { left : false, report : false });
