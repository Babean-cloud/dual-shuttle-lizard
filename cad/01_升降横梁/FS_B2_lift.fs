FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// ============================================================================
// 模板。新建 cad/FS_<名>.fs 时整份复制，只改：文件头、PARAMS 键列表、假设常量、零件函数、特征。
// "配色" 和 "辅助函数" 两节不要改。规则见 CLAUDE.md 的 CAD 一节；刚体和连接器见 design/B2_骨架.md §2.1。
// ============================================================================

// B2_lift：升降刚体 = 两侧滑架（含滑块、轴承式球保持架和下挂支架）+ 横梁主段（铝型材，前缘上下各一道凹槽，D18/D19）+ 顶面被动滚轮组（7 只滚轮套在一根通轴上，通轴由 8 只轴承座固定在横梁顶的滚轮腔里）。B2_骨架 §2.1、§2 第 3–4 项；运动副 J07。
// 坐标同 B2_骨架 §0：原点在地板、底盘中心正下方；X 舱宽方向（面向墙右为 +），Y 朝墙，Z 向上。FS 里单位 mm。
// 零位姿态：横梁底在接件高度 zb_rcv。小车滑动连接器的零位在 ±stow_x（收拢停放位）。
// 不在本刚体：立柱和 HGR20 导轨（B2_base）、翻折段（B2_fold）、小车（B2_cart）、齿条（位置未定，暂不画）。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS bm_L bm_d bm_h bm_t bm_y0 cf_rec cf_slot cf_D col_x col_y1 car_d car_drop car_span
//+ zb_rcv stow_x bm_y1 j09_y j09_z j10_z pin_d col_b col_d
const P_bm_L = 1500;   // bm_L = 1.5 m
const P_bm_d = 100;   // bm_d = 0.1 m
const P_bm_h = 85;   // bm_h = 0.085 m
const P_bm_t = 5;   // bm_t = 0.005 m
const P_bm_y0 = 670;   // bm_y0 = 0.67 m
const P_cf_rec = 42;   // cf_rec = 0.042 m
const P_cf_slot = 22;   // cf_slot = 0.022 m
const P_cf_D = 35;   // cf_D = 0.035 m
const P_col_x = 620;   // col_x = 0.62 m
const P_col_y1 = 620;   // col_y1 = 0.62 m
const P_car_d = 50;   // car_d = 0.05 m
const P_car_drop = 50;   // car_drop = 0.05 m
const P_car_span = 200;   // car_span = 0.2 m
const P_zb_rcv = 140;   // zb_rcv = 0.14 m
const P_stow_x = 250;   // stow_x = 0.25 m
const P_bm_y1 = 770;   // bm_y1 = 0.77 m
const P_j09_y = 720;   // j09_y = 0.72 m
const P_j09_z = 225;   // j09_z = 0.225 m
const P_j10_z = 182.5;   // j10_z = 0.1825 m
const P_pin_d = 12;   // pin_d = 0.012 m
const P_col_b = 60;   // col_b = 0.06 m
const P_col_d = 80;   // col_d = 0.08 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const R_BEAM = 4;       // 假设：横梁外棱圆角
const LIP_T = 6;        // 假设：凹槽上、下唇厚（沿 Z）
const HOOK = 8;         // 假设：顶唇前端向下的钩高（拉轮顶在钩的背面）
const ROLL_D = 20;      // 假设：顶面被动滚轮直径（顶部高出梁顶 3 mm）
const ROLL_L = 90;      // 假设：每只滚轮长（沿 X）
const KN_R = 11;        // 同 B2_fold：J09 铰筒外半径
const KN_PIN = P_pin_d / 2;      // J09 铰销半径（参数 pin_d）
const KF0 = -30;        // 同 B2_fold：翻折段中间铰筒 y 范围（相对 j09_y）
const KF1 = -10;
const KL0 = -48;        // 主梁后铰筒 y 范围（相对 j09_y）
const KL1 = -32;
const KL2 = -8;         // 主梁前铰筒 y 范围；前端 j09_y + 6 < 顶槽起点 bm_y1 - cf_rec
const KL3 = 6;
const ROD_X0 = 715;     // 假设：翻折推杆固定端销心 |X|（在履带外缘 700 之外）；活动端在 B2_fold ROD_X
const ROD_Z = 128;      // 同 B2_fold：推杆两端销心高
const ROD_GAP = 14;     // 同 B2_fold
const ROD_LUG_T = 6;    // 同 B2_fold
const RACK_T = 3;       // 假设：J11 齿条嵌入钩前面的深度（m1.5，前面与钩面齐平）
const RACK_H = 6;       // 假设：齿条高（钩高 HOOK 以内）
const BALL_R = 1.18;    // 滑块钢珠半径：球心在导轨 V 形钢珠沟（沟底半宽 8.5、高 0.62 × 18）的角平分线上，同时贴住沟的两个斜面
const BALL_X = 9.96;    // 钢珠中心离导轨中线（= 沟底 8.5 + 1.46，切点离沟斜面 1.198 ≥ BALL_R）
const RACE_Y = 11.16;   // 钢珠中心离导轨安装面（= 导轨高 18 × 0.62，同 stdRail 沟底）
const BALL_P = 6;       // 假设：钢珠间距（只画承载段一排）
const SOCK_R = 2.03;    // 假设：滑块滚道弧形凹槽半径（= 保持架外弧 CAGE_RO + 0.15 间隙）
const CAGE_RI = 1.28;   // 假设：保持架内弧半径（球心到内弧面 = 钢珠半径 1.18 + 0.10）
const CAGE_RO = 1.88;   // 假设：保持架外弧半径（保持架厚 0.6）
const CAGE_A = 60;      // 假设：保持架包角半角（度，绕朝滑块方向包住钢珠）
const CAGE_PR = 1.45;   // 假设：保持架球形口袋半径（袋口 Ø 2×sqrt(1.45²−1.28²)≈1.36 < 钢珠 Ø2.36，钢珠卡在袋里）
const CAGE_NS = 8;      // 假设：保持架圆弧用几段折线近似
const ANC_T = 10;       // 假设：链端锚座厚（沿 X，贴在链条外侧面上）
const ANC_H = 16;       // 假设：锚座高
const ANC_LO = 80;      // 假设：下锚座离滑架底（B2_base 张紧板顶在 z = trk_h + 10 + 40 + 45 = 215）
const ROLL_N = 7;       // 假设：滚轮只数，排在中线 ±0.33 m（行李越梁区）
const RB_HX = 398;      // 假设：顶面滚轮腔半长（沿 X）；腔比滚轮组（±375）长，两端给端座留位置
const RB_Y0 = 25;       // 假设：滚轮腔前边（相对横梁前面 bm_y0）
const RB_Y1 = 55;       // 假设：滚轮腔后边
const RB_DEP = 18;      // 假设：滚轮腔深（从梁顶往下，= ROLL_D − 2）；腔底固定轴承座
const SH_D = 10;        // 假设：滚轮通轴直径 Ø10；两端插进端座盲孔约 17 深
const ROL_BORE = 10.6;  // 假设：滚轮、轴承座内孔（套在通轴上，单边留 0.3）
const BLK_W = 18;       // 假设：轴承座宽（沿 X，落在滚轮之间 20 的空档里，两侧各留 1）
const BLK_T = 5;        // 假设：轴承座底板厚
const BLK_FW = 28;      // 假设：轴承座底板宽（沿 Y，打 2 颗 M4）
const BLK_BW = 16;      // 假设：轴承座座体宽（沿 Y，托住通轴）
const SC_D = 4.5;       // 假设：M4 固定螺钉过孔 Ø4.5、沉孔 Ø7（深 BLK_T − 0.5）
const SC_CB = 7;
const SC_Y0 = 9.5;      // 假设：固定螺钉离座中线（沿 Y）的偏距
const SET_D = 5;        // 假设：端座 M5 紧定螺钉过孔 Ø5、顶部沉孔 Ø7（深 2）
const SET_CB = 7;
const BLK_L = 60;       // 假设：滑块长（沿 Z）；HGH20 外形见 stdBlock（宽 44，y 4…30）
const BLK_Y1 = 30;      // 假设：滑块前面离立柱前面的距离；再往前到 car_d 是滑架板
const PLATE_W = 90;     // 假设：滑架板宽（沿 X）
const R_PLATE = 8;      // 假设：滑架板竖棱圆角
const SLOT_W = 20;      // 假设：滑架板长圆减重孔宽（沿 X）；长度 = 两滑块之间的空档
const CAP_C = 3;        // 假设：横梁两端端面外棱倒角（须小于 R_BEAM，否则端面圆角弧会缩成一点）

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

// 横梁主段：铝型材。截面（yz）：箱形，前缘顶部、底部各向里凹一道槽（深 cf_rec、高 cf_slot），D18/D19。
//   顶槽：上唇前端向下一个钩（HOOK），竖轴拉轮装在槽里、向前顶在钩背面；横轴防抬轮在上唇下面滚。
//   底槽：下唇就是承重台阶，横轴承重轮坐在上面。推轮压在两槽之间的前面。
// 箱形主体挖空（壁厚 bm_t），两端封闭；中段顶面铣一条通长的滚轮腔，装滚轮组（另一个零件）；
// 腔下不挖空，留实心腹板托住腔底（轴承座螺钉拧在腹板上）。
function beam(context is Context, id is Id) returns Query
{
    const x1 = P_bm_L / 2;
    const y0 = P_bm_y0;
    const y1 = P_bm_y0 + P_bm_d;
    const yr = y1 - P_cf_rec;                   // 槽底（凹进去后的前面）
    const z0 = P_zb_rcv;
    const z1 = P_zb_rcv + P_bm_h;
    const zt0 = z1 - LIP_T - P_cf_slot;         // 顶槽下沿
    const zb1 = z0 + LIP_T + P_cf_slot;         // 底槽上沿
    const body = polyPrism(context, id + "prof", yzPlane(-x1),
        [[y0, z0], [y1, z0], [y1, z0 + LIP_T], [yr, z0 + LIP_T], [yr, zb1], [y1, zb1],
         [y1, zt0], [yr, zt0], [yr, z1 - LIP_T], [y1 - LIP_T, z1 - LIP_T], [y1 - LIP_T, z1 - LIP_T - HOOK],
         [y1, z1 - LIP_T - HOOK], [y1, z1], [y0, z1]],
        vector(1, 0, 0), P_bm_L);
    filletAt(context, id + "fil", body, [[0, y0, z0], [0, y0, z1]], R_BEAM);
    // 空心：只挖箱形主体部分（槽后面），唇和钩保持实心，避免薄壁抽壳失败。两端各留 bm_t 封板；
    // 中段（滚轮腔范围）不挖空：cavB 挖左半、cavB2 挖右半，中间留实心腹板，腔底和轴承座螺钉才落在料上
    cut(context, id + "cav", body, qUnion([
        boxMM(context, id + "cavB", -x1 + P_bm_t, -(RB_HX + 6), y0 + P_bm_t, yr - P_bm_t, z0 + P_bm_t, z1 - P_bm_t),
        boxMM(context, id + "cavB2", RB_HX + 6, x1 - P_bm_t, y0 + P_bm_t, yr - P_bm_t, z0 + P_bm_t, z1 - P_bm_t)]));
    // 顶面滚轮腔：中段一条通槽（原来每只滚轮一个窝，现在整段铣通），腔底落在上面留的实心腹板上
    cut(context, id + "pockets", body, boxMM(context, id + "pk", -RB_HX, RB_HX, y0 + RB_Y0, y0 + RB_Y1, z1 - RB_DEP, z1 + 1));
    return body;
}

// J11 齿条：嵌在顶槽钩的前面（先铣浅槽再放钢齿条，前面与钩面齐平，不凸出横梁前面）；xa..xb 一段
function rackStrip(context is Context, id is Id, bm is Query, xa, xb) returns Query
{
    const zg = P_zb_rcv + P_bm_h - LIP_T - HOOK / 2;
    const y1 = P_bm_y0 + P_bm_d;
    cut(context, id + "slot", bm, boxMM(context, id + "sb", xa - 1, xb + 1, y1 - RACK_T, y1 + 1, zg - RACK_H / 2, zg + RACK_H / 2));
    return boxMM(context, id + "r", xa, xb, y1 - RACK_T, y1, zg - RACK_H / 2, zg + RACK_H / 2);
}
// J09 主梁端铰接（k = ±1）：两节铰筒（并进主梁）+ 让开翻折段中间铰筒的槽 + 铰销孔；返回 { pin, rod }
// 三节铰筒都在顶槽后面的箱体段（y < bm_y1 - cf_rec），不挡小车拉轮过接缝。翻折推杆固定端叉座在主梁端下面
function hingeLift(context is Context, id is Id, bm is Query, k)
{
    const xh = k * P_bm_L / 2;
    const zh = P_j09_z;
    const kn = qUnion([cylY(context, id + "k0", xh, P_j09_y + KL0, P_j09_y + KL1, zh, KN_R),
        cylY(context, id + "k1", xh, P_j09_y + KL2, P_j09_y + KL3, zh, KN_R)]);
    join(context, id + "kj", qUnion([bm, kn]));
    cut(context, id + "kc", bm, qUnion([
        boxMM(context, id + "nt", xh - k * (KN_R + 1), xh + k * 9, P_j09_y + KF0 - 1, P_j09_y + KF1 + 1, zh - KN_R - 1, zh + KN_R + 1),
        cylY(context, id + "kb", xh, P_j09_y + KL0 - 1, P_j09_y + KL3 + 1, zh, KN_PIN)]));
    // 铰销 Ø8：穿过三节铰筒（两端卡簧不画）
    const pin = cylY(context, id + "pin", xh, P_j09_y + KL0, P_j09_y + KL3, zh, KN_PIN);
    // 翻折推杆固定端叉座（销轴沿 Y）
    var rod = [];
    for (var j in [-1, 1])
    {
        const ya = P_j09_y + j * ROD_GAP / 2;
        const yb = P_j09_y + j * (ROD_GAP / 2 + ROD_LUG_T);
        const ear = qUnion([boxMM(context, id + ("rd" ~ (j + 1)), k * (ROD_X0 - 10), k * (ROD_X0 + 10), ya, yb, ROD_Z, P_zb_rcv),
            cylY(context, id + ("re" ~ (j + 1)), k * ROD_X0, ya, yb, ROD_Z, 10)]);
        join(context, id + ("rj" ~ (j + 1)), ear);
        cut(context, id + ("rh" ~ (j + 1)), ear, cylY(context, id + ("rc" ~ (j + 1)), k * ROD_X0, ya - j, yb + j, ROD_Z, 4));
        rod = append(rod, ear);
    }
    return { "pin" : pin, "rod" : qUnion(rod) };
}

// 顶面被动滚轮 ×7：轴沿 X，行李沿 Y 越梁时在上面滚，顶部高出梁顶 3 mm。
// 每只滚轮中间有通孔，套在通轴上空转（不是散放在窝里）；轴向由两侧轴承座挡住，各留 1 mm
function topRollers(context is Context, id is Id) returns Query
{
    var rs = [];
    const pitch = 660 / (ROLL_N - 1);
    const zc = P_zb_rcv + P_bm_h + 3 - ROLL_D / 2;
    for (var k = 0; k < ROLL_N; k += 1)
    {
        const xc = -330 + pitch * k;
        const r = cylX(context, id + ("r" ~ k), xc - ROLL_L / 2, xc + ROLL_L / 2, P_bm_y0 + 40, zc, ROLL_D / 2);
        cut(context, id + ("rb" ~ k), r, cylX(context, id + ("rc" ~ k), xc - ROLL_L / 2 - 1, xc + ROLL_L / 2 + 1, P_bm_y0 + 40, zc, ROL_BORE / 2));
        rs = append(rs, r);
    }
    return qUnion(rs);
}

// 顶滚轮通轴：Ø10 一根，穿过 7 只滚轮；两端插进两只端座的盲孔里（各约 17 mm 深），轴掉不出来
function topRollerShaft(context is Context, id is Id) returns Query
{
    const zc = P_zb_rcv + P_bm_h + 3 - ROLL_D / 2;
    return cylX(context, id + "sh", -(RB_HX - 5), RB_HX - 5, P_bm_y0 + 40, zc, SH_D / 2);
}

// 顶滚轮轴承座 ×8（6 只中间座 + 2 只端座）：底板坐在滚轮腔底上，各用 2 颗 M4 沉头螺钉拧进横梁腹板；
// 座体内孔托住通轴。中间座正好坐在相邻两只滚轮之间（对每只滚轮留 1 mm），把滚轮逐个隔开、不会挤到一侧；
// 两只端座的轴孔做成盲孔（外侧留 0.5 壁厚），顶面再各钻 1 个 M5 紧定螺钉孔压住轴，防窜动、防转。
// 座体顶面 226，比滚轮顶面 228 低 2 mm，行李只碰滚轮
function topRollerBlocks(context is Context, id is Id) returns Query
{
    const yc = P_bm_y0 + 40;
    const zc = P_zb_rcv + P_bm_h + 3 - ROLL_D / 2;
    const z1 = P_zb_rcv + P_bm_h;
    const zf = z1 - RB_DEP;                     // 滚轮腔底
    var bs = [];
    var i = 0;
    for (var xc in [-385, -275, -165, -55, 55, 165, 275, 385])
    {
        const foot = boxMM(context, id + ("f" ~ i), xc - BLK_W / 2, xc + BLK_W / 2, yc - BLK_FW / 2, yc + BLK_FW / 2, zf, zf + BLK_T);
        const body = boxMM(context, id + ("b" ~ i), xc - BLK_W / 2, xc + BLK_W / 2, yc - BLK_BW / 2, yc + BLK_BW / 2, zf + BLK_T, z1 + 1);
        const blk = qUnion([foot, body]);
        join(context, id + ("j" ~ i), blk);
        try silent
        {
            filletAt(context, id + ("ff" ~ i), blk, [[xc - BLK_W / 2, yc - BLK_FW / 2, zf + 2], [xc + BLK_W / 2, yc - BLK_FW / 2, zf + 2],
                [xc - BLK_W / 2, yc + BLK_FW / 2, zf + 2], [xc + BLK_W / 2, yc + BLK_FW / 2, zf + 2],
                [xc - BLK_W / 2, yc - BLK_BW / 2, zf + 9], [xc + BLK_W / 2, yc - BLK_BW / 2, zf + 9],
                [xc - BLK_W / 2, yc + BLK_BW / 2, zf + 9], [xc + BLK_W / 2, yc + BLK_BW / 2, zf + 9]], 2);
        }
        var tools = [];
        if (abs(xc) > 380)
        {
            // 端座：轴孔盲孔（外侧留壁）+ 顶部 M5 紧定螺钉孔
            const so = (xc > 0) ? 1 : -1;
            tools = append(tools, cylX(context, id + ("hb" ~ i), xc - so * BLK_W, xc + so * (BLK_W / 2 - 0.5), yc, zc, ROL_BORE / 2));
            tools = append(tools, cylZ(context, id + ("sc" ~ i), xc, yc, zc + 3, z1 + 2, SET_D / 2));
            tools = append(tools, cylZ(context, id + ("sb" ~ i), xc, yc, z1 - 2, z1 + 2, SET_CB / 2));
        }
        else
        {
            tools = append(tools, cylX(context, id + ("hb" ~ i), xc - BLK_W, xc + BLK_W, yc, zc, ROL_BORE / 2));
        }
        for (var j in [-1, 1])
        {
            tools = append(tools, cylZ(context, id + ("s" ~ i ~ (j + 1)), xc, yc + j * SC_Y0, zf - 8, zf + 0.5, SC_D / 2));
            tools = append(tools, cylZ(context, id + ("c" ~ i ~ (j + 1)), xc, yc + j * SC_Y0, zf + 0.5, zf + BLK_T, SC_CB / 2));
        }
        cut(context, id + ("hc" ~ i), blk, qUnion(tools));
        bs = append(bs, blk);
        i += 1;
    }
    return qUnion(bs);
}

// 长圆孔（沿 y 穿过）：中心 (x, zc)，宽 w（沿 x），长 L（沿 z，两端半圆），y 从 ya 到 yb。只用来当切刀
function obroundY(context is Context, id is Id, x, zc, w, L, ya, yb) returns Query
{
    const r = w / 2;
    const dz = L / 2 - r;                       // 两端半圆的圆心离中心的距离
    var tools = [boxMM(context, id + "bx", x - r, x + r, ya, yb, zc - dz, zc + dz)];
    tools = append(tools, cylY(context, id + "c1", x, ya, yb, zc - dz, r));
    tools = append(tools, cylY(context, id + "c2", x, ya, yb, zc + dz, r));
    return qUnion(tools);
}

// 轴承式球保持架：一条弧形带沿球列方向包住钢珠朝滑块的一侧（±CAGE_A），带上按球距开 10 个球形口袋。
// 袋口直径 2×sqrt(CAGE_PR² − CAGE_RI²) ≈ 1.36 < 钢珠 Ø2.36 → 钢珠卡在口袋里掉不出来；口袋间距 = BALL_P → 钢珠挤不到一侧。
// 保持架整体嵌在滑块滚道的弧形凹槽（SOCK_R）里，四周留 0.15。实物就是滚珠轴承 / 直线导轨的保持器（cage）。
function ballCage(context is Context, id is Id, xc, j, zb) returns Query
{
    const yc = P_col_y1 + RACE_Y;
    var pts = [];
    for (var k = 0; k <= CAGE_NS; k += 1)                    // 内弧：+A → −A（角度以朝滑块方向为 0）
    {
        const a = (CAGE_A - 2 * CAGE_A * k / CAGE_NS) * degree;
        pts = append(pts, [xc + j * (BALL_X + CAGE_RI * cos(a)), yc + CAGE_RI * sin(a)]);
    }
    for (var k = 0; k <= CAGE_NS; k += 1)                    // 外弧：−A → +A
    {
        const a = (-CAGE_A + 2 * CAGE_A * k / CAGE_NS) * degree;
        pts = append(pts, [xc + j * (BALL_X + CAGE_RO * cos(a)), yc + CAGE_RO * sin(a)]);
    }
    const strip = polyPrism(context, id + "cg", xyPlane(zb + 0.5), pts, vector(0, 0, 1), BLK_L - 1);
    var pk = [];
    for (var zq = zb + BALL_P / 2; zq < zb + BLK_L; zq += BALL_P)
    {
        opSphere(context, id + ("pk" ~ round(zq)), { "center" : v(xc + j * BALL_X, yc, zq), "radius" : CAGE_PR * MM });
        pk = append(pk, qCreatedBy(id + ("pk" ~ round(zq)), EntityType.BODY));
    }
    cut(context, id + "pc", strip, qUnion(pk));
    return strip;
}

// 滑架（+X 侧）：两只滑块（stdBlock，滚道里装有钢珠和轴承式保持架）+ 滑架板。板的下段贴住横梁后面，就是下挂支架
function carriage(context is Context, id is Id) returns Query
{
    const xc = P_col_x;
    const zLo = P_zb_rcv + P_car_drop;          // 下滑块底面
    const zHi = zLo + P_car_span + BLK_L;       // 上滑块顶面（两滑块中心距 car_span）
    // 两只滑块 HGH20（stdBlock）：frame 原点在立柱前面、滑块中心高，局部 z = 滑动方向。骑在立柱的 HGR20 导轨上，导轨属于 B2_base
    const blkLo = stdBlock(context, id + "blkLo", frame(xc, P_col_y1, zLo + BLK_L / 2, vector(1, 0, 0), vector(0, 0, 1)), BLK_L);
    const blkHi = stdBlock(context, id + "blkHi", frame(xc, P_col_y1, zLo + P_car_span + BLK_L / 2, vector(1, 0, 0), vector(0, 0, 1)), BLK_L);
    const plate = boxMM(context, id + "plate", xc - PLATE_W / 2, xc + PLATE_W / 2, P_col_y1 + BLK_Y1, P_col_y1 + P_car_d, P_zb_rcv, zHi);
    const yb = P_col_y1 + BLK_Y1;               // 滑架板后面：倒后面两条竖棱（前面贴横梁，不倒）
    const zm = (P_zb_rcv + zHi) / 2;
    filletAt(context, id + "fil", plate, [[xc - PLATE_W / 2, yb, zm], [xc + PLATE_W / 2, yb, zm]], R_PLATE);
    // 两个长圆减重孔：开在两滑块之间的空档（下滑块顶面到上滑块底面），下段贴横梁的部分不动（接触面）
    const zGap0 = zLo + BLK_L;                  // 空档下沿（下滑块顶面）
    const zGap1 = zLo + P_car_span;             // 空档上沿（上滑块底面）
    const slotL = (zGap1 - zGap0 - SLOT_W) / 2; // 两孔之间留一条宽 SLOT_W 的筋
    const yA = yb - 10;
    const yB = P_col_y1 + P_car_d + 10;
    const slotA = obroundY(context, id + "slA", xc, zGap0 + slotL / 2, SLOT_W, slotL, yA, yB);
    const slotB = obroundY(context, id + "slB", xc, zGap1 - slotL / 2, SLOT_W, slotL, yA, yB);
    cut(context, id + "slot", plate, qUnion([slotA, slotB]));
    // J08 链端锚座 ×2（10-16）：滑架板外缘往后伸到立柱外侧的提升链，上下各一只。链条在这一段断开，两头分别夹在锚座上
    //（链条外侧面在 x = col_x + col_b/2 + 8，见 B2_base）。锚座焊在滑架板背面
    const xa0 = xc + P_col_b / 2 + 8;
    const ym = P_col_y1 - P_col_d / 2;
    var anc = [];
    // 下锚座抬高 ANC_LO：滑架在最低位时要在下链轮张紧板（顶在链轮中心 +45）之上；上锚座让开 30：滑架在最高位时不碰上链轮
    for (var zz in [P_zb_rcv + ANC_LO, zHi - ANC_H - 30])
    {
        const an = boxMM(context, id + ("an" ~ round(zz)), xa0, xa0 + ANC_T, ym - 6, P_col_y1 + BLK_Y1 + 8, zz, zz + ANC_H);   // 伸进滑架板 8 mm 并成一体（板背面竖棱倒过 R，只贴面会断开）
        try silent { filletAt(context, id + ("anf" ~ round(zz)), an, [[xa0 + ANC_T, ym - 6, zz + ANC_H / 2]], 3); }
        anc = append(anc, an);
    }
    // 滑块扣住导轨：两侧各一排钢珠，夹在 HGR20 导轨侧面的钢珠沟（半宽 8.5）和滑块滚道之间滚动，
    // 摩擦小、只能沿导轨滑。模板 stdBlock 不改；钢珠和保持架单独成件（见下面钢珠/保持架段）
    // 滑块侧滚道：在两只滑块的槽壁上各铣一条弧形凹槽（半径 SOCK_R，与球列同轴，曲面包住钢珠的滑块侧），
    // 轴承式保持架嵌在这条槽里、钢珠卡在保持架口袋中——钢珠掉不出来，也不会沿沟道挤到一侧
    var bk = 0;
    for (var bq in [[blkLo, zLo], [blkHi, zLo + P_car_span]])
    {
        var gv = [];
        for (var j in [-1, 1])
        {
            gv = append(gv, cylZ(context, id + ("rw" ~ bk ~ (j + 1)), xc + j * BALL_X, P_col_y1 + RACE_Y, bq[1] - 1, bq[1] + BLK_L + 1, SOCK_R));
        }
        cut(context, id + ("rwc" ~ bk), bq[0], qUnion(gv));
        bk += 1;
    }
    // 钢珠：每只滑块两侧各一排（实物每排 10 颗、间距 BALL_P），坐在导轨钢珠沟里滚动。为控制零件数，
    // 每排只画两端露在外面的两颗（共 8 颗），保持架仍按球距开满口袋。钢珠保持独立零件（同实物）
    var balls = [];
    var bi = 0;
    for (var zb in [zLo, zLo + P_car_span])
    {
        for (var j in [-1, 1])
        {
            var zqs = [];
            for (var zq = zb + BALL_P / 2; zq < zb + BLK_L; zq += BALL_P)
            {
                zqs = append(zqs, zq);
            }
            for (var zq in [zqs[0], zqs[size(zqs) - 1]])
            {
                opSphere(context, id + ("ball" ~ bi), { "center" : v(xc + j * BALL_X, P_col_y1 + RACE_Y, zq), "radius" : BALL_R * MM });
                balls = append(balls, qCreatedBy(id + ("ball" ~ bi), EntityType.BODY));
                bi += 1;
            }
        }
    }
    // 轴承式保持架 ×4：每排球一条（见 ballCage），把钢珠卡在口袋里、间距固定
    var cages = [];
    var ci = 0;
    for (var zb in [zLo, zLo + P_car_span])
    {
        for (var j in [-1, 1])
        {
            cages = append(cages, ballCage(context, id + ("cg" ~ ci), xc, j, zb));
            ci += 1;
        }
    }
    const all = qUnion([plate, blkLo, blkHi, qUnion(anc)]);    join(context, id + "join", all);
    return qUnion([all, qUnion(balls), qUnion(cages)]);
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 lift", "Feature Type Description" : "B2 lift body: carriages with ball cages, grooved beam main section, top roller assembly on a through-shaft" }
export const b2Lift = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        // 勾上 = 在 FeatureScript 控制台打印零件名、包络盒和连接器名，检查完取消勾选
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const bm = beam(context, id + "beam");
        // J09 两端铰接（翻折段铰筒、铰销、推杆固定端叉座）
        const hR = hingeLift(context, id + "hgR", bm, 1);
        const hL = hingeLift(context, id + "hgL", bm, -1);
        paint(context, rackStrip(context, id + "rack", bm, -P_bm_L / 2 + 1, P_bm_L / 2 - 1), "B2_lift_J11_rack", C_DRIVE);
        paint(context, bm, "B2_lift_beam", C_FRAME);
        paint(context, hR.pin, "B2_lift_J09_pin_R", C_DRIVE);
        paint(context, hL.pin, "B2_lift_J09_pin_L", C_DRIVE);
        paint(context, hR.rod, "B2_lift_J09_rod_clevis_R", C_BRACKET);
        paint(context, hL.rod, "B2_lift_J09_rod_clevis_L", C_BRACKET);

        const zMid = P_j10_z;
        paint(context, topRollers(context, id + "rollers"), "B2_lift_top_rollers", C_ALU);
        paint(context, topRollerShaft(context, id + "rshaft"), "B2_lift_top_roller_shaft", C_DRIVE);
        paint(context, topRollerBlocks(context, id + "rblocks"), "B2_lift_top_roller_block", C_BRACKET);

        const carR = carriage(context, id + "carR");
        const carL = mirrorX(context, id + "carL", carR);
        paint(context, carR, "B2_lift_carriage_R", C_BRACKET);
        paint(context, carL, "B2_lift_carriage_L", C_BRACKET);

        // J07 升降：一个 Slider，连接器放在中线、横梁后面底边，z 轴向上。B2_base 上的 MC_J07_base 放同一点
        connector(context, id + "mcJ07", bm, "MC_J07_lift", v(0, P_bm_y0, P_zb_rcv), vector(0, 0, 1));
        // J09 翻折段铰轴：横梁端部上缘中点，轴沿 Y
        connector(context, id + "mcJ09R", bm, "MC_J09_lift_R", v(P_bm_L / 2, P_j09_y, P_j09_z), vector(0, 1, 0));
        connector(context, id + "mcJ09L", bm, "MC_J09_lift_L", v(-P_bm_L / 2, P_j09_y, P_j09_z), vector(0, 1, 0));
        // J10 小车横移：横梁前面、半高，零位在 ±stow_x，z 轴朝外（两侧都是往外为正）
        connector(context, id + "mcJ10R", bm, "MC_J10_lift_R", v(P_stow_x, P_bm_y1, zMid), vector(1, 0, 0));
        connector(context, id + "mcJ10L", bm, "MC_J10_lift_L", v(-P_stow_x, P_bm_y1, zMid), vector(-1, 0, 0));

        if (definition.report)
        {
            printReport(context, id, "B2 lift");
        }
    }, { report : false });
