FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// ============================================================================
// 模板。新建 cad/FS_<名>.fs 时整份复制，只改：文件头、PARAMS 键列表、假设常量、零件函数、特征。
// "配色" 和 "辅助函数" 两节不要改。规则见 CLAUDE.md 的 CAD 一节；刚体和连接器见 design/B2_骨架.md §2.1。
// ============================================================================

// B2_arm：吸盘摆臂刚体（骨架 §2.4 的 T11，左右各一，Left side 选侧）= 钢方管臂 + 根部转轴 / 轮毂（随臂转）+ 末端球铰座占位 + 分度锁止接触块占位。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向（面向墙右为 +），Y 朝墙，Z 向上。FS 里单位 mm。
// 零位姿态：停放 —— 臂从竖直转轴（铲远心侧边以外 arm_off、吸盘中心高度）向 −Y 后伸，末端球座在臂端；不加伸缩杆。
// 位置全部暂定（J15 / J16 尚未统一）：转轴 y = sh_y0 + 110（拖车停在铲后段）；连接器为临时坐标。
// 10-16 细化：空心方管 + 顶部加强板 + 轴端螺母；J16 锁销移到臂方向反侧（配合 T10 的 D 形分度板）；
//   J17 由占位块改为球窝杯 + 插头 + 橡胶回中圈，球窝轴线偏 SOCK_ANG。停放时吸盘朝内（用户 10-16 定），
//   由铲根后面的停放挡片（T07）拨到 −90° 一侧；不加竖轴。
// 不属于本刚体：分度锁销盘本体与锁销导向座（T10）、吸盘（T12）、拖车导轨（T07）。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_B2_arm.fs
// <<PARAMS stow_x sh_w sh_t zsh pad_z arm_off arm_b arm_t sh_y0 piv_d lock_r lock_d
const P_stow_x = 250;   // stow_x = 0.25 m
const P_sh_w = 460;   // sh_w = 0.46 m
const P_sh_t = 35;   // sh_t = 0.035 m
const P_zsh = 170;   // zsh = 0.17 m
const P_pad_z = 130;   // pad_z = 0.13 m
const P_arm_off = 50;   // arm_off = 0.05 m
const P_arm_b = 30;   // arm_b = 0.03 m
const P_arm_t = 2.5;   // arm_t = 0.0025 m
const P_sh_y0 = 905;   // sh_y0 = 0.905 m
const P_piv_d = 12;   // piv_d = 0.012 m
const P_lock_r = 40;   // lock_r = 0.04 m
const P_lock_d = 10;   // lock_d = 0.01 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const PARK_OFF = 110;   // 暂定：转轴（拖车停放位）在铲后缘之前 PARK_OFF；J15/J16 位置未统一
const PH_BALL = 18;     // 球心在方管末端之外的距离（= 原占位块半边长，连接器 MC_J17_arm 位置不变）
const GUS_L = 40;       // 假设：顶部三角加强板沿臂长
const CUP_R = 15;       // 假设：球窝杯体外半径
const CUP_BACK = 8;     // 假设：杯体从球心往后（背离开口）的长度；再长会碰到方管末端
const CUP_FRONT = 5;    // 假设：杯体从球心往开口方向的长度
const BALL_R = 10;      // 假设：球头半径（T12 同值；腔体再大 1 mm）
const NECK_R = 5;       // 假设：球头颈半径（T12 同值）
const PLUG_L = 30;      // 假设：球窝插头伸进方管的长度
const SOCK_ANG = -45;   // 球窝轴线相对臂方向的转角（°）：−90°…0° 工作 / 停放范围的中间
const SHAFT_IN = 70;    // 转轴从轮毂底往下插入拖车轴承座的长度（上下两只轴承，10-16）
const FL_T = 6;         // 假设：锁止法兰厚
const PIN_IN = 6;       // 假设：锁销插进分度板的深度（只管锁，不当转轴）
const SHAFT_ADD = 4;    // 假设：转轴直径 = piv_d + SHAFT_ADD
const IDX_R = P_lock_r;          // 锁销中心离转轴（参数 lock_r，T10 分度孔同半径）
const LOCK_R = P_lock_d / 2;     // 锁销半径（参数 lock_d）
const SOL_R = 9;        // 假设：拔销电磁铁外半径（小型推拉式，约 Ø18 × 22）
const SOL_H = 22;       // 假设：电磁铁高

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

// 暂定坐标（J15 / J16 未统一）：转轴在拖车上、铲远心侧边以外 arm_off、吸盘中心高度
const Y_PIV = P_sh_y0 + PARK_OFF;
const X_PIV = P_stow_x + P_sh_w / 2 + P_arm_off;
const Z_PIV = P_zsh + P_sh_t + P_pad_z;
const ARM_L = X_PIV - P_stow_x;          // 臂长：向里摆到铲中线时臂端落在铲中心

// 臂本体（焊成一件）：竖直转轴 + 轮毂 + 钢方管臂（零位向 −Y 停放）+ 顶部三角加强板 + 轴端锁紧螺母；方管做成空心、末端开口插球窝
function armBody(context is Context, id is Id) returns Query
{
    const shaft = cylZ(context, id + "sh", X_PIV, Y_PIV, Z_PIV - 15 - SHAFT_IN, Z_PIV + 35, P_piv_d / 2 + SHAFT_ADD / 2);   // 10-16：往下穿过拖车上下两只轴承，插入 SHAFT_IN
    const hub = cylZ(context, id + "hb", X_PIV, Y_PIV, Z_PIV - 15, Z_PIV + 25, 22);
    const t = P_arm_b / 2;
    const bar = boxMM(context, id + "bar", X_PIV - t, X_PIV + t, Y_PIV - ARM_L, Y_PIV, Z_PIV - t, Z_PIV + t);
    // 顶部三角加强板（YZ 平面，厚 4）：方管顶 → 轮毂侧面
    const gus = polyPrism(context, id + "gu", yzPlane(X_PIV - 2),
        [[Y_PIV - 20 - GUS_L, Z_PIV + t], [Y_PIV - 20, Z_PIV + t], [Y_PIV - 20, Z_PIV + 25]], vector(1, 0, 0), 4);
    const nut = cylZ(context, id + "nt", X_PIV, Y_PIV, Z_PIV + 25, Z_PIV + 31, 9);
    const all = qUnion([shaft, hub, bar, gus, nut]);
    join(context, id + "j", all);
    // 空心方管：从末端往里镗到轮毂外缘之前（壁厚 arm_t）
    const ti = t - P_arm_t;
    cut(context, id + "tube", all, boxMM(context, id + "tb", X_PIV - ti, X_PIV + ti, Y_PIV - ARM_L - 1, Y_PIV - 26, Z_PIV - ti, Z_PIV + ti));
    return all;
}

// 末端球窝（J17）。吸盘背面的球头（T12）装在里面，橡胶回中、±ball_max 挡圈。
// 球窝轴线在臂坐标里从臂方向转 SOCK_ANG（向铲前方一侧）：吸盘法线相对臂方向在
//   向里 −90° / 斜向 −45° / 前向 0° / 停放（朝内，10-16 用户定）−90°，全在 −45° ± 50° 之内。
//   停放时由铲根后面的停放挡片（T07）把吸盘拨到 −90° 一侧靠住。
// 球窝 = 杯体（沿球窝轴线）+ 插进方管末端开口的插头（与管壁不重叠），一个零件。
function sockDir() returns Vector
{
    const a = (-90 + SOCK_ANG) * degree;      // 零位臂方向 −90°（−Y），再转 SOCK_ANG
    return vector(cos(a), sin(a), 0);
}

function ballPh(context is Context, id is Id) returns Query
{
    const c = vector(X_PIV, Y_PIV - ARM_L - PH_BALL, Z_PIV);
    const d = sockDir();
    fCylinder(context, id + "cup", { "bottomCenter" : (c - d * CUP_BACK) * MM, "topCenter" : (c + d * CUP_FRONT) * MM, "radius" : CUP_R * MM });
    const ti = P_arm_b / 2 - P_arm_t - 0.5;
    const plug = boxMM(context, id + "pg", X_PIV - ti, X_PIV + ti, c[1] + 10, Y_PIV - ARM_L + PLUG_L, Z_PIV - ti, Z_PIV + ti);
    const all = qUnion([qCreatedBy(id + "cup", EntityType.BODY), plug]);
    join(context, id + "j", all);
    opSphere(context, id + "cav", { "center" : c * MM, "radius" : (BALL_R + 1) * MM });
    fCylinder(context, id + "mo", { "bottomCenter" : c * MM, "topCenter" : (c + d * (CUP_FRONT + 2)) * MM, "radius" : (NECK_R + 2) * MM });
    cut(context, id + "c", all, qUnion([qCreatedBy(id + "cav", EntityType.BODY), qCreatedBy(id + "mo", EntityType.BODY)]));
    return all;
}

// 球窝口的橡胶回中圈（兼 ±ball_max 挡圈）
function bootRing(context is Context, id is Id) returns Query
{
    const c = vector(X_PIV, Y_PIV - ARM_L - PH_BALL, Z_PIV);
    const d = sockDir();
    fCylinder(context, id + "o", { "bottomCenter" : (c + d * CUP_FRONT) * MM, "topCenter" : (c + d * (CUP_FRONT + 3)) * MM, "radius" : CUP_R * MM });
    fCylinder(context, id + "i", { "bottomCenter" : (c + d * (CUP_FRONT - 1)) * MM, "topCenter" : (c + d * (CUP_FRONT + 4)) * MM, "radius" : (NECK_R + 3) * MM });
    const ring = qCreatedBy(id + "o", EntityType.BODY);
    cut(context, id + "c", ring, qCreatedBy(id + "i", EntityType.BODY));
    return ring;
}

// J16 锁止（10-16 用户定：锁销在摆臂关节上方，只管锁，不当转轴）：轮毂底部一圈法兰盘随臂转；
// 法兰上、摆臂方向的反侧（半径 IDX_R）立一只常闭拔销电磁铁，锁销向下穿过法兰插进拖车的分度板（插入 PIN_IN）
function lockTop(context is Context, id is Id) returns map
{
    const zf = Z_PIV - 15;                                   // 法兰底 = 分度板顶
    const yl = Y_PIV + IDX_R;                                // 停放时臂朝 −Y → 锁销在 +Y
    const fl = cylZ(context, id + "fl", X_PIV, Y_PIV, zf, zf + FL_T, IDX_R + 9);
    cut(context, id + "fh", fl, qUnion([cylZ(context, id + "fc", X_PIV, Y_PIV, zf - 1, zf + FL_T + 1, 22),
        cylZ(context, id + "fp", X_PIV, yl, zf - 1, zf + FL_T + 1, LOCK_R + 0.5)]));
    const pin = cylZ(context, id + "pn", X_PIV, yl, zf - PIN_IN, zf + FL_T, LOCK_R);
    const sol = qUnion([cylZ(context, id + "sb", X_PIV, yl, zf + FL_T, zf + FL_T + SOL_H, SOL_R),
        cylX(context, id + "sg", X_PIV + SOL_R - 2, X_PIV + SOL_R + 6, yl, zf + FL_T + SOL_H / 2, 3)]);
    join(context, id + "sj", sol);
    return { "fl" : fl, "pin" : pin, "sol" : sol };
}
// J16 分度锁座（随臂转）：轮毂侧面伸出一块托板 + 竖直销套，套里是弹簧锁销。
// 销套中心在**臂方向的反侧**、半径 IDX_R 处（停放时 = +Y），正对 T10 D 形分度板的孔；
//   这样 4 个工作位的孔都在转轴外侧，分度板不伸进行李通道。销尖向下插进孔里，托板上面是拔销电磁铁
function lockPh(context is Context, id is Id) returns Query
{
    const ys = Y_PIV + IDX_R;
    const plate = boxMM(context, id + "pl", X_PIV - 8, X_PIV + 8, Y_PIV + 20, ys + 8, Z_PIV - 30, Z_PIV - 15);
    const sleeve = cylZ(context, id + "sv", X_PIV, ys, Z_PIV - 44, Z_PIV - 30, 8);
    const all = qUnion([plate, sleeve]);
    join(context, id + "j", all);
    cut(context, id + "bore", all, cylZ(context, id + "bc", X_PIV, ys, Z_PIV - 45, Z_PIV - 14, LOCK_R));
    return all;
}

// J16 弹簧锁销：销尖伸到分度板孔里（板顶在锁座下 2 mm、板厚 8），上端是电磁铁的动铁芯
function lockPin(context is Context, id is Id) returns Query
{
    return cylZ(context, id + "s", X_PIV, Y_PIV + IDX_R, Z_PIV - 53, Z_PIV - 15, LOCK_R);
}

// J16 拔销电磁铁（常闭式：断电时弹簧把销压进孔 = 锁住；通电吸起销 = 解锁）。
// 坐在托板上、正对销套；出线头朝外（+X）。离转轴 IDX_R，避开轮毂（半径 22）和摆臂方管
function lockSolenoid(context is Context, id is Id) returns Query
{
    const ys = Y_PIV + IDX_R;
    const all = qUnion([cylZ(context, id + "b", X_PIV, ys, Z_PIV - 15, Z_PIV + SOL_H - 15, SOL_R),
        cylX(context, id + "g", X_PIV + SOL_R - 2, X_PIV + SOL_R + 6, ys, Z_PIV - 15 + SOL_H / 2, 3)]);
    join(context, id + "j", all);
    return all;
}

// 左件：镜像到 −X，再删掉右侧临时实体（左右件不能留在同一个刚体里）。
// 注意：镜像块的 id 用新名字（bodyL 等），保持每个父 id 的操作连续（opPattern 规则）
function mirrorAndDrop(context is Context, id is Id, q is Query) returns Query
{
    const mq = mirrorX(context, id + "m", q);
    opDeleteBodies(context, id + "d", { "entities" : q });
    return mq;
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 arm", "Feature Type Description" : "T11 suction swing arm: shaft, hub, square-tube arm, PH ball socket and index-lock contact" }
export const b2Arm = defineFeature(function(context is Context, id is Id, definition is map)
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
        var qBody = armBody(context, id + "body");
        var qBall = ballPh(context, id + "ball");
        const lk = lockTop(context, id + "lk");
        var qFl = lk.fl;
        var qPn = lk.pin;
        var qSl = lk.sol;
        var qBoot = bootRing(context, id + "boot");
        if (definition.left)
        {
            qBody = mirrorAndDrop(context, id + "bodyL", qBody);
            qBall = mirrorAndDrop(context, id + "ballL", qBall);
            qBoot = mirrorAndDrop(context, id + "bootL", qBoot);
            qFl = mirrorAndDrop(context, id + "flL", qFl);
            qPn = mirrorAndDrop(context, id + "pnL", qPn);
            qSl = mirrorAndDrop(context, id + "slL", qSl);
        }
        const sfx = definition.left ? "_L" : "_R";
        paint(context, qBody, "B2_arm_body" ~ sfx, C_FRAME);
        paint(context, qBall, "B2_arm_J17_socket" ~ sfx, C_BRACKET);
        paint(context, qBoot, "B2_arm_J17_boot" ~ sfx, C_RUBBER);
        paint(context, qFl, "B2_arm_J16_index_flange" ~ sfx, C_FRAME);
        paint(context, qPn, "B2_arm_J16_lockpin" ~ sfx, C_BRACKET);
        paint(context, qSl, "B2_arm_J16_solenoid" ~ sfx, C_BRACKET);
        // 连接器（临时位置；正式值整合时改坐标，名字不变）
        // J16 竖直转轴：与 MC_J16_puller 同一点，+Z；J17 球铰：末端球座中心，与 MC_J17_pad 配 Ball
        const sgn = definition.left ? -1 : 1;
        connector(context, id + "mcJ16", qBody, "MC_J16_arm" ~ sfx, v(sgn * X_PIV, Y_PIV, Z_PIV), vector(0, 0, 1));
        connector(context, id + "mcJ17", qBall, "MC_J17_arm" ~ sfx, v(sgn * X_PIV, Y_PIV - ARM_L - PH_BALL, Z_PIV), vector(0, 1, 0));

        if (definition.report)
        {
            printReport(context, id, "B2 arm");
        }
    }, { left : false, report : false });
