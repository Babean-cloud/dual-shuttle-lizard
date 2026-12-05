FeatureScript 3095;
import(path : "onshape/std/common.fs", version : "3095.0");

// B2_base：底盘刚体（骨架 §2.4 的 T01，单件）= 3 条履带（带 + 车架 + 驱动链轮 + 导向轮）+ 两根立柱（脚板 + 矩形管）
//   + 后斜撑 + 立柱前面 HGR20 导轨（J07）+ 立柱外侧提升链静态示意（J08）+ 单道甲板（带面 + 两侧开口导槽，J18）
//   + 车尾设备箱（电池 / 电控，兼作配重）+ 占位：过渡带止挡。B2_运动副 J01 J03 J07 J08 J18。
// 细节遍 v1（10-16）：驱动链轮改带齿（stdSprocket）；车架顶板 / 侧板四角倒圆，左右外侧履带外板各开 4 只减重窗；
//   立柱方管加管口端盖；提升链 = 两块链板 + 销轴 + 上下链轮；车尾设备箱拆成电池箱 + 电控箱（电控箱前面开散热百叶）。
// 细节遍 v2（10-16）：柱顶门架横梁（把两柱与甲板补成闭合框）+ 两端三角肋；甲板头部压条；方管竖棱 R6、端盖加大、脚板螺栓；
//   斜撑开长圆减重槽、四角倒圆；履带侧板下角改 R20；提升链链轮改带齿；设备箱顶面减重线槽、侧面拉手窝、顶部出线座；甲板头竖棱 R10。
// 细节遍 v3（10-16 深夜）：修 v2 bug——提升链链轮的"内侧裁切盒"要跟 k 走（xo - k*30），否则 k=-1 时会把整只链轮切掉（只留轮毂残段）。
// 坐标同 B2_骨架 §0；FS 里单位 mm。原点在地板、底盘中心正下方。
// 履带：带圈在 z 0..TRK_BELT_H，车架顶板在 TRK_BELT_H+2..trk_h；立柱、甲板、设备箱都站在车架顶板上（不压在运动的带上）。
// 甲板：尾端带面 = trk_h + dk_t，向前缓升到横梁顶 + 10（B2_运动副 J03）；头部止于横梁后面前 DK_HEAD_GAP。
// 不属于本刚体：升降滑块与横梁（B2_lift）、过渡带（B2_bridge）、FPC。
// 注意：annotation 里的名字只用 ASCII；中文只写注释。

// ---------------------------------------------------------------- 参数（自动生成）
// 在下一行列出要用的参数键（空格分隔，可以用 //+ 续行），然后运行 python -I cad/fs_tool.py sync cad/FS_<名>.fs
// <<PARAMS trk_w trk_xc trk_y0 trk_y1 trk_h col_x col_b col_d col_t col_y1 col_top brace_y
//+ dk_w dk_y0 dk_t zb_rcv bm_h bm_y0 fpc_z dk_tail_dz
const P_trk_w = 450;   // trk_w = 0.45 m
const P_trk_xc = 475;   // trk_xc = 0.475 m
const P_trk_y0 = -540;   // trk_y0 = -0.54 m
const P_trk_y1 = 800;   // trk_y1 = 0.8 m
const P_trk_h = 120;   // trk_h = 0.12 m
const P_col_x = 620;   // col_x = 0.62 m
const P_col_b = 60;   // col_b = 0.06 m
const P_col_d = 80;   // col_d = 0.08 m
const P_col_t = 5;   // col_t = 0.005 m
const P_col_y1 = 620;   // col_y1 = 0.62 m
const P_col_top = 1100;   // col_top = 1.1 m
const P_brace_y = -300;   // brace_y = -0.3 m
const P_dk_w = 620;   // dk_w = 0.62 m
const P_dk_y0 = -570;   // dk_y0 = -0.57 m
const P_dk_t = 52;   // dk_t = 0.052 m
const P_zb_rcv = 140;   // zb_rcv = 0.14 m
const P_bm_h = 85;   // bm_h = 0.085 m
const P_bm_y0 = 670;   // bm_y0 = 0.67 m
const P_fpc_z = 204;   // fpc_z = 0.204 m
const P_dk_tail_dz = 15;   // dk_tail_dz = 0.015 m
// PARAMS>>

// ---------------------------------------------------------------- 假设常量（参数表里没有、只影响外观的尺寸，mm）
const MM = millimeter;
const TRK_BELT_H = 98;  // 假设：履带带圈高（车架顶板在它上面 2 mm）
const TRK_BELT_T = 8;   // 假设：带厚
const TRK_SIDE_T = 10;  // 假设：车架侧板厚（沿 X）
const SPR_R = 40;       // 假设：后端驱动链轮半径
const IDL_R = 35;       // 假设：前端导向轮半径
const AX_R = 12;        // 假设：轮毂电机心轴半径（10-17）
const FOOT_W = 100;     // 假设：立柱脚板沿 X 宽
const FOOT_T = 10;      // 假设：立柱脚板厚
const BRACE_W = 40;     // 假设：后斜撑沿 X 宽
const BRACE_TOP = 890;  // 假设：后斜撑上端高
const RAIL_Z0 = 140;    // 假设：导轨下端（= zb_rcv，滑块最低在其上 50）
const CHAIN_W = 8;      // 假设：链条示意沿 X 厚（贴立柱外侧面）
const TS_OFF = 12;      // 假设：张紧板内侧面离立柱外侧面（= 链轮厚）
const SPK_R = 20;       // 假设：提升链轮半径
const DK_HEAD_GAP = 10; // 假设：甲板头部离横梁后面
const DK_RISE = 10;     // B2_运动副 J03：甲板头部带面高出横梁顶
const DK_BELT_T = 2;    // 假设：甲板带厚
const DK_WEB_T = 4;     // 假设：C 形导轨腹板厚（贴托板侧面，兼作甲板边梁）
const DK_CH_W = 35;     // C 形导轨总宽：腹板 4 + 槽宽 31（Ø40×15 鼻口轮中心 |x| = hw + 20 = 330，同 B2_bridge NW_X）
const DK_CH_H = 52;     // C 形导轨高：上翼板 5 + 轮径 40 + 上下间隙 2 + 下翼板 5（轮心 = 带面 − 27，同 B2_bridge NW_DZ）
const DK_FL_T = 5;      // 假设：翼板厚
const DK_BED_T = 6;     // 假设：铝托板厚
const DK_DRUM_R = 20;   // 假设：尾部电动滚筒 / 头部改向辊半径（都 Ø40，回程带平行走在横梁下面）

const PT_FLANGE = 6;    // 假设：柱顶横梁端头连接板厚（贴立柱内侧面，不插进方管）
const BOX_X0 = 360;     // 假设：车尾设备箱内侧 |X|（让开过渡带鼻口轮吊板 |x| ≤ 350 的扫掠）
const BOX_X1 = 690;     // 假设：车尾设备箱外侧 |X|
const BOX_Y1 = -345;    // 假设：电控箱前面（= 原设备箱前面，让开后斜撑下端）
const BOX_H = 180;      // 假设：电池箱高
const BAT_Y1 = -450;    // 假设：电池箱前面（设备箱分体后，与电控箱留 6 缝）
const CTL_Y0 = -444;    // 假设：电控箱后面
const CTL_H = 160;      // 假设：电控箱高（比电池箱矮）
const WIN_HL = 54;      // 假设：车架侧板减重窗半长（沿 Y）
const WIN_HH = 14;      // 假设：车架侧板减重窗半高（沿 Z）
const PH_STOP_L = 5;    // 临时、非接口尺寸：过渡带止挡沿 Y 厚
const DK_STOP_F = P_bm_y0 - 170;   // 10-18：J18 前止挡后面 y（= 鼻口最前 bm_y0 − 150，再减鼻口轮前缘 20；同 B2_bridge NW_Y）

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

// 沿 X 拉伸的 (y, z) 截面
function prismX(context is Context, id is Id, xa, xb, pts is array) returns Query
{
    return polyPrism(context, id, yzPlane(min(xa, xb)), pts, vector(1, 0, 0), abs(xb - xa));
}

// 跑道形（侧视两端半圆）实体：y0..y1、z0..z1，轴沿 X
function stadium(context is Context, id is Id, xa, xb, y0, y1, z0, z1) returns Query
{
    const r = (z1 - z0) / 2;
    const parts = qUnion([boxMM(context, id + "m", xa, xb, y0 + r, y1 - r, z0, z1),
        cylX(context, id + "a", xa, xb, y0 + r, z0 + r, r), cylX(context, id + "b", xa, xb, y1 - r, z0 + r, r)]);
    join(context, id + "j", parts);
    return parts;
}

// 一条履带：带圈（空心跑道）、车架（顶板 + 两侧板，外板开窗）、带齿驱动链轮、导向轮。返回 map
function makeTrack(context is Context, id is Id, xc) returns map
{
    const hw = P_trk_w / 2;
    const bx = hw - TRK_SIDE_T - 2;                       // 带半宽（离侧板 2 mm）
    const belt = stadium(context, id + "belt", xc - bx, xc + bx, P_trk_y0, P_trk_y1, 0, TRK_BELT_H);
    cut(context, id + "bc", belt, stadium(context, id + "bin", xc - bx - 1, xc + bx + 1,
        P_trk_y0 + TRK_BELT_T, P_trk_y1 - TRK_BELT_T, TRK_BELT_T, TRK_BELT_H - TRK_BELT_T));
    // 车架顶板：四角 R10
    const top = boxMM(context, id + "top", xc - hw, xc + hw, P_trk_y0 + 10, P_trk_y1 - 10, TRK_BELT_H + 2, P_trk_h);
    filletAt(context, id + "tf", top, [[xc - hw, P_trk_y0 + 10, TRK_BELT_H + 12], [xc + hw, P_trk_y0 + 10, TRK_BELT_H + 12],
        [xc - hw, P_trk_y1 - 10, TRK_BELT_H + 12], [xc + hw, P_trk_y1 - 10, TRK_BELT_H + 12]], 10);
    // 侧板：四角 R6；左右外侧履带的外板开 4 只减重窗（窗正对带圈空腔）
    const s0 = boxMM(context, id + "s0", xc - hw, xc - hw + TRK_SIDE_T, P_trk_y0 + 60, P_trk_y1 - 60, 30, TRK_BELT_H + 2);
    const s1 = boxMM(context, id + "s1", xc + hw - TRK_SIDE_T, xc + hw, P_trk_y0 + 60, P_trk_y1 - 60, 30, TRK_BELT_H + 2);
    if (abs(xc) > 1)
    {
        const so = (xc > 0) ? s1 : s0;
        const xm = (xc > 0) ? xc + hw - TRK_SIDE_T / 2 : xc - hw + TRK_SIDE_T / 2;
        var wt = [];
        var wi = 0;
        for (var yw in [-290, -10, 270, 550])
        {
            wt = append(wt, boxMM(context, id + ("w" ~ wi), xm - 8, xm + 8, yw - WIN_HL, yw + WIN_HL, 65 - WIN_HH, 65 + WIN_HH));
            wi += 1;
        }
        cut(context, id + "wc", so, qUnion(wt));
        var wp = [];
        for (var yw in [-290, -10, 270, 550])
        {
            wp = append(wp, [xm, yw - WIN_HL, 65 - WIN_HH]);
            wp = append(wp, [xm, yw + WIN_HL, 65 - WIN_HH]);
            wp = append(wp, [xm, yw - WIN_HL, 65 + WIN_HH]);
            wp = append(wp, [xm, yw + WIN_HL, 65 + WIN_HH]);
        }
        filletAt(context, id + "wf", so, wp, 10);
    }
    filletAt(context, id + "s0f", s0, [[xc - hw + TRK_SIDE_T / 2, P_trk_y0 + 60, TRK_BELT_H + 2],
        [xc - hw + TRK_SIDE_T / 2, P_trk_y1 - 60, TRK_BELT_H + 2]], 6);
    filletAt(context, id + "s1f", s1, [[xc + hw - TRK_SIDE_T / 2, P_trk_y0 + 60, TRK_BELT_H + 2],
        [xc + hw - TRK_SIDE_T / 2, P_trk_y1 - 60, TRK_BELT_H + 2]], 6);
    try silent { filletAt(context, id + "s0b", s0, [[xc - hw + TRK_SIDE_T / 2, P_trk_y0 + 60, 30],
        [xc - hw + TRK_SIDE_T / 2, P_trk_y1 - 60, 30]], 20); }   // 细节遍 v2：底板下角大圆
    try silent { filletAt(context, id + "s1b", s1, [[xc + hw - TRK_SIDE_T / 2, P_trk_y0 + 60, 30],
        [xc + hw - TRK_SIDE_T / 2, P_trk_y1 - 60, 30]], 20); }
    const frm = qUnion([top, s0, s1]);
    join(context, id + "fj", frm);
    const r0 = TRK_BELT_H / 2;
    const spr = stdSprocket(context, id + "spr", frame(xc, P_trk_y0 + r0, r0, vector(0, 1, 0), vector(1, 0, 0)), SPR_R - 2, 2 * bx - 12, 12);
    // 10-17 J01 驱动：后链轮做成轮毂电机（电机 + 行星减速 + 抱闸都在链轮壳里，外壳转、心轴不转），心轴两端插在轴座板上。
    // 轴座板 ×4：车架两侧板前后端各补一块（侧板只到 y0+60 / y1−60，原来链轮和导向轮的轴都没有支点）
    cut(context, id + "sb", spr, cylX(context, id + "sbc", xc - bx, xc + bx, P_trk_y0 + r0, r0, AX_R + 0.5));
    var brk = [];
    var bi = 0;
    for (var ys in [[P_trk_y0 + 10, P_trk_y0 + 59], [P_trk_y1 - 59, P_trk_y1 - 10]])
    {
        for (var xs in [[xc - hw, xc - hw + TRK_SIDE_T], [xc + hw - TRK_SIDE_T, xc + hw]])
        {
            const bk = boxMM(context, id + ("bk" ~ bi), xs[0], xs[1], ys[0], ys[1], 20, TRK_BELT_H + 2);
            try silent { filletAt(context, id + ("bkf" ~ bi), bk, [[(xs[0] + xs[1]) / 2, ys[0], 20], [(xs[0] + xs[1]) / 2, ys[1], 20]], 8); }
            brk = append(brk, bk);
            bi += 1;
        }
    }
    const axle = cylX(context, id + "ax", xc - hw + TRK_SIDE_T, xc + hw - TRK_SIDE_T, P_trk_y0 + r0, r0, AX_R);   // 轮毂电机心轴（固定）
    const idl = cylX(context, id + "idl", xc - bx + 2, xc + bx - 2, P_trk_y1 - r0, r0, IDL_R);
    const ia = cylX(context, id + "ia", xc - hw + TRK_SIDE_T, xc + hw - TRK_SIDE_T, P_trk_y1 - r0, r0, 8);          // 导向轮轴（两端顶在轴座板上）
    join(context, id + "iaj", qUnion([idl, ia]));
    return { "belt" : belt, "frame" : frm, "wheels" : idl, "drive" : spr, "axle" : axle, "brackets" : qUnion(brk) };
}

// 一根立柱（k = ±1）：脚板 + 矩形管（空心）、后斜撑、HGR20 导轨、外侧提升链示意。返回 map
function makeColumn(context is Context, id is Id, k) returns map
{
    const c = k * P_col_x;
    const hb = P_col_b / 2;
    const y0 = P_col_y1 - P_col_d;
    const foot = boxMM(context, id + "ft", c - FOOT_W / 2, c + FOOT_W / 2, y0 - 20, P_col_y1 + 20, P_trk_h, P_trk_h + FOOT_T);
    const z0 = P_trk_h + FOOT_T;
    const tube = boxMM(context, id + "tb", c - hb, c + hb, y0, P_col_y1, z0, P_col_top);
    cut(context, id + "tc", tube, boxMM(context, id + "tin", c - hb + P_col_t, c + hb - P_col_t, y0 + P_col_t, P_col_y1 - P_col_t, z0 + P_col_t, P_col_top - P_col_t));
    try silent { filletAt(context, id + "te", tube, [[c - hb, y0, 600], [c + hb, y0, 600], [c - hb, P_col_y1, 600], [c + hb, P_col_y1, 600]], 6); }   // 细节遍 v2：方管竖棱倒圆
    const cap = boxMM(context, id + "cap", c - hb - 5, c + hb + 5, y0 - 5, P_col_y1 + 5, P_col_top - 8, P_col_top);   // 细节遍 v2：管口端盖加大
    try silent { filletAt(context, id + "cf", cap, [[c - hb - 5, y0 - 5, P_col_top - 4], [c + hb + 5, y0 - 5, P_col_top - 4], [c - hb - 5, P_col_y1 + 5, P_col_top - 4], [c + hb + 5, P_col_y1 + 5, P_col_top - 4]], 5); }
    var colL = [foot, tube, cap];
    var bi = 0;
    for (var by in [y0 - 10, P_col_y1 + 10])   // 细节遍 v2：脚板四角螺栓头
    {
        for (var bx in [c - FOOT_W / 2 + 10, c + FOOT_W / 2 - 10])
        {
            colL = append(colL, cylZ(context, id + ("bolt" ~ bi), bx, by, z0 - 2, z0 + 6, 8));
            bi += 1;
        }
    }
    const col = qUnion(colL);
    join(context, id + "cj", col);
    const brace = prismX(context, id + "br", c - BRACE_W / 2, c + BRACE_W / 2,
        [[P_brace_y - 30, P_trk_h], [P_brace_y + 30, P_trk_h], [y0, BRACE_TOP], [y0, BRACE_TOP + 60]]);
    // 细节遍 v2：斜撑开长圆减重槽（平行于斜边）+ 四角倒圆
    cut(context, id + "bsc", brace, prismX(context, id + "bs", c - BRACE_W / 2, c + BRACE_W / 2,
        [[-279, 150], [434, 830], [457, 830], [-258, 150]]));
    try silent { filletAt(context, id + "bsf", brace, [[c, -279, 150], [c, 434, 830], [c, 457, 830], [c, -258, 150]], 5); }
    try silent { filletAt(context, id + "brf", brace, [[c, P_brace_y - 30, P_trk_h], [c, P_brace_y + 30, P_trk_h], [c, y0, BRACE_TOP], [c, y0, BRACE_TOP + 60]], 8); }
    const rail = stdRail(context, id + "rl", frame(c, P_col_y1, RAIL_Z0, vector(1, 0, 0), vector(0, 0, 1)), P_col_top - 10 - RAIL_Z0);
    // 提升链（静态示意，细节遍）：两块链板 + 销轴（头露出 1 mm）+ 上下两只带齿链轮，并成一个零件
    const xo = c + k * hb;
    const ym = y0 + P_col_d / 2;
    const zLo = z0 + 40;
    const zHi = P_col_top - 20;
    const cha = boxMM(context, id + "cha", xo, xo + k * 3, ym - 18, ym + 18, zLo + SPK_R - 5, zHi - SPK_R + 5);
    const chb = boxMM(context, id + "chb", xo + k * 5, xo + k * 8, ym - 18, ym + 18, zLo + SPK_R - 5, zHi - SPK_R + 5);
    var chain = qUnion([cha, chb]);
    var si = 0;
    for (var zc in [zLo, zHi])   // 细节遍 v2：链轮去轮毂台阶，切成带齿轮
    {
        const spr = stdSprocket(context, id + ("sk" ~ si), frame(xo + k * 6, ym, zc, vector(0, 1, 0), vector(k, 0, 0)), SPK_R - 2, 12, 10);
        // 内侧裁切盒 xo - k*30：跟着 k 走（曾写成 xo - 30，把 k=-1 的链轮整只切掉）
        cut(context, id + ("skt" ~ si), spr, qUnion([
            boxMM(context, id + ("ska" ~ si), xo - k * 30, xo, ym - 30, ym + 30, zc - 30, zc + 30),
            boxMM(context, id + ("skb" ~ si), xo + k * 12, xo + k * 42, ym - 30, ym + 30, zc - 30, zc + 30)]));
        chain = qUnion([chain, spr]);
        si += 1;
    }
    var ci = 0;
    for (var zp in [210, 300, 390, 480, 570, 660, 750, 840, 930, 1020])
    {
        chain = qUnion([chain, cylX(context, id + ("chp" ~ ci), xo, xo + k * (CHAIN_W + 1), ym, zp, 4)]);
        ci += 1;
    }
    join(context, id + "chj", chain);
    // J08 下链轮张紧 + 传动（10-16）：下链轮是主动轮，轴装在一块开竖向长孔的张紧板上；张紧板靠两根垫块离开立柱外侧面，
    // 下面一根张紧螺杆往上顶。轴穿过张紧板，外面的链轮由一段水平链条接车尾提升电机（B2_运动副 J08）
    const xs = xo + k * TS_OFF;                      // 张紧板内侧面（= 链轮外侧面）
    const zb0 = P_trk_h + FOOT_T + 1;               // 垫块底（立柱脚板之上）
    var sup = [];
    for (var j in [-1, 1])
    {
        sup = append(sup, boxMM(context, id + ("tsp" ~ (j + 1)), xo, xs, ym + j * 22, ym + j * 30, zb0, zLo + 45));
    }
    sup = append(sup, boxMM(context, id + "tsb", xs, xs + k * 6, ym - 30, ym + 30, zb0, zb0 + 8));      // 螺杆座
    const tplate = boxMM(context, id + "tpl", xs, xs + k * 6, ym - 30, ym + 30, zLo - 25, zLo + 45);
    cut(context, id + "tps", tplate, qUnion([boxMM(context, id + "tpsb", xs - k, xs + k * 7, ym - 5, ym + 5, zLo - 12, zLo + 12),
        cylX(context, id + "tpsa", xs - k, xs + k * 7, ym, zLo - 12, 5), cylX(context, id + "tpsc", xs - k, xs + k * 7, ym, zLo + 12, 5)]));
    sup = append(sup, tplate);
    sup = append(sup, cylZ(context, id + "tsc", xs + k * 3, ym, zb0 + 8, zLo - 25, 3));                    // 张紧螺杆
    // 水平传动链（B2_运动副 J08）：下链轮轴伸出张紧板，外面再装一只链轮；车尾轴承座上一只同样的链轮（接车尾提升电机，电机在电控箱里）；
    // 两只链轮之间一段 08B 链沿履带顶水平走，1:1
    const axl = cylX(context, id + "axl", xo + k * 12, xs + k * 18, ym, zLo, 5);   // 从立柱链轮外侧面起，穿过张紧板长孔
    const spF = stdSprocket(context, id + "spF", frame(xs + k * 12, ym, zLo, vector(0, 1, 0), vector(k, 0, 0)), SPK_R - 2, 12, 10);
    const yR = BOX_Y1 + 25;
    const spR = stdSprocket(context, id + "spR", frame(xs + k * 12, yR, zLo, vector(0, 1, 0), vector(k, 0, 0)), SPK_R - 2, 12, 10);
    // 两只链轮都裁掉超出链轮厚度（xs+6 .. xs+18）的轮毂，免得顶进张紧板 / 轴承座
    var si2 = 0;
    for (var spq in [[spF, ym], [spR, yR]])
    {
        cut(context, id + ("spt" ~ si2), spq[0], qUnion([
            boxMM(context, id + ("spa" ~ si2), xs - k * 30, xs + k * 6, spq[1] - 30, spq[1] + 30, zLo - 30, zLo + 30),
            boxMM(context, id + ("spb" ~ si2), xs + k * 18, xs + k * 48, spq[1] - 30, spq[1] + 30, zLo - 30, zLo + 30)]));
        si2 += 1;
    }
    const axR = cylX(context, id + "axR", xs + k * 6, xs + k * 18, yR, zLo, 5);
    const runT = boxMM(context, id + "rnT", xs + k * 9, xs + k * 15, yR, ym, zLo + SPK_R - 3, zLo + SPK_R + 1);
    const runB = boxMM(context, id + "rnB", xs + k * 9, xs + k * 15, yR, ym, zLo - SPK_R - 1, zLo - SPK_R + 3);
    const drv = qUnion([axl, spF, spR, axR, runT, runB]);
    join(context, id + "drj", drv);
    // 车尾链轮轴承座：站在侧履带车架顶板上
    var pil = [boxMM(context, id + "pil0", xs + k * 18, xs + k * 30, yR - 15, yR + 15, P_trk_h, zLo + 15)];    return { "col" : col, "brace" : brace, "rail" : rail, "chain" : chain, "lsup" : qUnion(concatenateArrays([sup, pil])), "ldrv" : drv };
}

// 甲板带面高随 y 线性变化：尾端 = FPC 辊面 − dk_tail_dz（[D21]），升到横梁顶 + DK_RISE；与 check_b2 / B2_bridge deckTop 同一公式
function dkTop(y)
{
    const za = P_fpc_z - P_dk_tail_dz;
    const zb = P_zb_rcv + P_bm_h + DK_RISE;
    return za + (zb - za) * (y - P_dk_y0) / (P_bm_y0 - P_dk_y0);
}

// 沿甲板斜面的条带：顶 = 带面 + hi，底 = 带面 + lo
function dkStrip(context is Context, id is Id, xa, xb, lo, hi, ya, yb) returns Query
{
    return prismX(context, id, xa, xb, [[ya, dkTop(ya) + lo], [yb, dkTop(yb) + lo], [yb, dkTop(yb) + hi], [ya, dkTop(ya) + hi]]);
}

// 圆弧采样点（(y, z) 平面，角度单位度，从 a0 走到 a1，含两端），给带环多边形用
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

// 闭合带环：外轮廓（滚筒半径 + 带厚）减内轮廓，沿 X 拉伸。前辊在 (yh, zh)、后辊在 (yd, zd)，同半径 r
function beltLoop(context is Context, id is Id, xa, xb, yd, zd, yh, zh, r, t) returns Query
{
    const outer = prismX(context, id + "o", xa, xb, concatenateArrays([arcPts(yh, zh, r + t, 90, -90, 10), arcPts(yd, zd, r + t, -90, -270, 10)]));
    cut(context, id + "c", outer, prismX(context, id + "i", xa - 1, xb + 1, concatenateArrays([arcPts(yh, zh, r, 90, -90, 10), arcPts(yd, zd, r, -90, -270, 10)])));
    return outer;
}

// 甲板（D21）：两根开口朝外的 C 形导轨兼作甲板边梁；尾部 Ø40 电动滚筒、头部 Ø40 改向辊；闭合 PU 带环：
// 上带压在 6 mm 铝托板上，托板由 3 根方管横梁托住（横梁两端焊在导轨腹板上，在带环里面），回程带从横梁下面走回去；
// 支腿在两侧导轨底下（带宽以外），不挡回程带。过渡带鼻口轮在 C 形槽里：下翼板上滚、上翼板防脱，轮轴从开口伸出。
function makeDeck(context is Context, id is Id) returns map
{
    const hw = P_dk_w / 2;
    const ya = P_dk_y0;
    const yb = P_bm_y0 - DK_HEAD_GAP;
    const yd = ya + DK_DRUM_R + DK_BELT_T;     // 尾滚筒中心 y
    const yh = yb - DK_DRUM_R - DK_BELT_T;     // 头辊中心 y
    const zd = dkTop(yd) - DK_BELT_T - DK_DRUM_R;
    const zh = dkTop(yh) - DK_BELT_T - DK_DRUM_R;
    // 托板（在带环里，上带下面）
    const bed = dkStrip(context, id + "bd", -hw, hw, -DK_BELT_T - DK_BED_T, -DK_BELT_T, yd + DK_DRUM_R + 2, yh - DK_DRUM_R - 2);
    var frame = [bed];
    var k = 0;
    for (var yc in [-450, -50, 350])
    {
        const zt = dkTop(yc) - DK_BELT_T - DK_BED_T;
        frame = append(frame, boxMM(context, id + ("cb" ~ k), -hw, hw, yc - 15, yc + 15, zt - 30, zt));
        k += 1;
    }
    const body = qUnion(frame);
    join(context, id + "fj", body);
    // 支腿 ×6：在 C 形导轨下翼板底下，落在两侧履带车架顶板上
    var legs = [];
    k = 0;
    for (var yc in [-450, -50, 350])
    {
        for (var s in [-1, 1])
        {
            legs = append(legs, boxMM(context, id + ("lg" ~ k ~ (s + 1)), s * (hw + 8), s * (hw + 28), yc - 15, yc + 15, P_trk_h, dkTop(yc) - DK_CH_H));
        }
        k += 1;
    }
    // 闭合带环 + 两根滚筒（轴头插进导轨腹板）
    const belt = beltLoop(context, id + "bt", -hw + 5, hw - 5, yd, zd, yh, zh, DK_DRUM_R, DK_BELT_T);
    const rollers = qUnion([
        cylX(context, id + "dr", -hw + 5, hw - 5, yd, zd, DK_DRUM_R),
        cylX(context, id + "da", -hw, hw, yd, zd, 8),
        cylX(context, id + "hr", -hw + 5, hw - 5, yh, zh, DK_DRUM_R),
        cylX(context, id + "ha", -hw, hw, yh, zh, 6)]);
    // C 形导轨 ×2（腹板贴托板侧面，上下翼板向外伸），两端止挡板封住槽口
    var rails = [];
    var stops = [];
    for (var s in [-1, 1])
    {
        const x0 = s * hw;
        const x1 = s * (hw + DK_WEB_T);
        const x2 = s * (hw + DK_CH_W);
        const r = qUnion([dkStrip(context, id + ("rw" ~ (s + 1)), x0, x1, -DK_CH_H, 0, ya, yb),
            dkStrip(context, id + ("rt" ~ (s + 1)), x1, x2, -DK_FL_T, 0, ya, yb - 20),
            dkStrip(context, id + ("rb" ~ (s + 1)), x1, x2, -DK_CH_H, -DK_CH_H + DK_FL_T, ya, yb - 20)]);
        join(context, id + ("rj" ~ (s + 1)), r);
        rails = append(rails, r);
        stops = append(stops, dkStrip(context, id + ("p0" ~ (s + 1)), x1, x2, -DK_CH_H + DK_FL_T, -DK_FL_T, ya, ya + PH_STOP_L));
        // 10-18：前止挡后移到 y = DK_STOP_F（鼻口轮前缘在鼻口后 20，鼻口最前 +520 = 横梁后 150；再往前过渡带尾部加深段会压到甲板尾端）
        stops = append(stops, dkStrip(context, id + ("p1" ~ (s + 1)), x1, x2, -DK_CH_H + DK_FL_T, -DK_FL_T, DK_STOP_F, DK_STOP_F + PH_STOP_L));
    }
    return { "body" : qUnion([body, qUnion(legs)]), "belt" : belt, "rollers" : rollers, "rails" : qUnion(rails), "stops" : qUnion(stops) };
}
// 柱顶门架横梁（细节遍 v2 新增）：把两根立柱在顶部连成闭合框（承力件成框）+ 两端三角肋。
// 箱形梁，两端焊连接板贴在立柱内侧面上（螺接，不插进方管）；位于柱后方平面（y 548..612），不影响升降横梁和滑块的 y 624..650 走廊。
function makePortal(context is Context, id is Id) returns Query
{
    const y0 = 548;
    const y1 = 612;
    const z0 = 996;
    const z1 = 1064;
    const xc = P_col_x - P_col_b / 2;          // 立柱内侧面 |x|（= 590）
    const bar = boxMM(context, id + "bar", -(xc - PT_FLANGE), xc - PT_FLANGE, y0, y1, z0, z1);
    cut(context, id + "hole", bar, boxMM(context, id + "inn", -(xc - PT_FLANGE - 12), xc - PT_FLANGE - 12, 560, 600, z0 + 12, z1 - 12));
    // 两端连接板：焊在横梁端头，贴在立柱内侧面上（螺接），比横梁上下各大 20
    const fR = boxMM(context, id + "flR", xc - PT_FLANGE, xc, y0, y1, z0 - 20, z1 + 20);
    const fL = boxMM(context, id + "flL", -xc, -(xc - PT_FLANGE), y0, y1, z0 - 20, z1 + 20);
    const ribR = polyPrism(context, id + "ribR", xzPlane(574), [[xc - 60, z0 + 9], [xc - PT_FLANGE, z0 + 9], [xc - PT_FLANGE, z0 - 76]], vector(0, 1, 0), 12);
    const ribL = polyPrism(context, id + "ribL", xzPlane(574), [[-(xc - 60), z0 + 9], [-(xc - PT_FLANGE), z0 + 9], [-(xc - PT_FLANGE), z0 - 76]], vector(0, 1, 0), 12);
    const all = qUnion([bar, fR, fL, ribR, ribL]);
    join(context, id + "j", all);
    try silent { filletAt(context, id + "f", all, [[300, y0, z0], [300, y1, z0], [300, y0, z1], [300, y1, z1]], 8); }
    return all;
}

// 车尾设备箱 ×2（站在两侧履带车架上，兼作配重；细节遍 v1/v2：前后分体、倒圆、百叶、顶面线槽、侧面拉手窝、顶部出线座）
// 电池箱（后，高）+ 电控箱（前，矮，前面开散热百叶）。返回 map
function makeRearEquipment(context is Context, id is Id) returns map
{
    var bat = [];
    var ctl = [];
    for (var k in [-1, 1])
    {
        const t = (k > 0) ? "R" : "L";
        const yb0 = P_trk_y0 + 10;
        const x0 = k * BOX_X0;
        const x1 = k * BOX_X1;
        const xm = k * (BOX_X0 + BOX_X1) / 2;
        const bx = boxMM(context, id + ("bat" ~ t), x0, x1, yb0, BAT_Y1, P_trk_h, P_trk_h + BOX_H);
        filletAt(context, id + ("batf" ~ t), bx, [[x0, yb0, P_trk_h + BOX_H / 2], [x1, yb0, P_trk_h + BOX_H / 2],
            [x0, BAT_Y1, P_trk_h + BOX_H / 2], [x1, BAT_Y1, P_trk_h + BOX_H / 2],
            [xm, yb0, P_trk_h + BOX_H], [xm, BAT_Y1, P_trk_h + BOX_H],
            [x0, (yb0 + BAT_Y1) / 2, P_trk_h + BOX_H], [x1, (yb0 + BAT_Y1) / 2, P_trk_h + BOX_H]], 8);
        var gr = [];   // 细节遍 v2：顶面减重线槽
        var gi = 0;
        for (var gx in [430, 520, 610])
        {
            gr = append(gr, boxMM(context, id + ("gr" ~ t ~ gi), k * (gx - 5), k * (gx + 5), yb0 + 15, BAT_Y1 - 15, P_trk_h + BOX_H - 4, P_trk_h + BOX_H + 6));
            gi += 1;
        }
        cut(context, id + ("grc" ~ t), bx, qUnion(gr));
        cut(context, id + ("hdc" ~ t), bx, boxMM(context, id + ("hd" ~ t), k * 665, k * 695, -500, -470, 175, 200));   // 细节遍 v2：侧面拉手窝
        try silent { filletAt(context, id + ("hdf" ~ t), bx, [[k * 678, -500, 175], [k * 678, -470, 175], [k * 678, -500, 200], [k * 678, -470, 200]], 6); }
        bat = append(bat, bx);
        const cx = boxMM(context, id + ("ctl" ~ t), x0, x1, CTL_Y0, BOX_Y1, P_trk_h, P_trk_h + CTL_H);
        filletAt(context, id + ("ctlf" ~ t), cx, [[x0, CTL_Y0, P_trk_h + CTL_H / 2], [x1, CTL_Y0, P_trk_h + CTL_H / 2],
            [x0, BOX_Y1, P_trk_h + CTL_H / 2], [x1, BOX_Y1, P_trk_h + CTL_H / 2],
            [xm, CTL_Y0, P_trk_h + CTL_H], [xm, BOX_Y1, P_trk_h + CTL_H],
            [x0, (CTL_Y0 + BOX_Y1) / 2, P_trk_h + CTL_H], [x1, (CTL_Y0 + BOX_Y1) / 2, P_trk_h + CTL_H]], 8);
        var vents = [];
        var vi = 0;
        for (var zv in [160, 200, 240])
        {
            vents = append(vents, boxMM(context, id + ("vent" ~ t ~ vi), k * 360, k * 670, BOX_Y1 - 6, BOX_Y1 + 6, zv - 4, zv + 4));
            vi += 1;
        }
        cut(context, id + ("ventc" ~ t), cx, qUnion(vents));
        cut(context, id + ("chdc" ~ t), cx, boxMM(context, id + ("chd" ~ t), k * 665, k * 695, -415, -385, 155, 180));   // 细节遍 v2：侧面拉手窝
        try silent { filletAt(context, id + ("chdf" ~ t), cx, [[k * 678, -415, 155], [k * 678, -385, 155], [k * 678, -415, 180], [k * 678, -385, 180]], 6); }
        const gd = qUnion([   // 细节遍 v2：顶部出线座 ×2
            cylZ(context, id + ("gd0" ~ t), k * 390, -425, P_trk_h + CTL_H - 4, P_trk_h + CTL_H + 10, 11),
            cylZ(context, id + ("gd1" ~ t), k * 470, -400, P_trk_h + CTL_H - 4, P_trk_h + CTL_H + 10, 11)]);
        join(context, id + ("gdj" ~ t), qUnion([cx, gd]));
        ctl = append(ctl, cx);
    }
    return { "bat" : qUnion(bat), "ctl" : qUnion(ctl) };
}

// ================================================================ 特征（一个特征 = 一个刚体的零件）

annotation { "Feature Type Name" : "B2 base", "Feature Type Description" : "T01: chassis (3 tracks, columns with braces and rails, lift chain, deck, rear equipment)" }
export const b2Base = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Print check report", "Default" : false }
        definition.report is boolean;
    }
    {
        const names = ["L", "C", "R"];
        var i = 0;
        for (var xc in [-P_trk_xc, 0, P_trk_xc])
        {
            const tk = makeTrack(context, id + ("trk" ~ names[i]), xc);
            paint(context, tk.belt, "B2_base_track_belt_" ~ names[i], C_RUBBER);
            paint(context, tk.frame, "B2_base_track_frame_" ~ names[i], C_FRAME);
            paint(context, tk.wheels, "B2_base_track_wheel_" ~ names[i], C_DRIVE);
            paint(context, tk.drive, "B2_base_track_hubmotor_" ~ names[i], C_DRIVE);
            paint(context, tk.axle, "B2_base_track_axle_" ~ names[i], C_BRACKET);
            paint(context, tk.brackets, "B2_base_track_axle_bracket_" ~ names[i], C_FRAME);
            i += 1;
        }
        // 10-17：三条履带车架之间的 25 mm 缝里各补 3 块连接块（螺接两侧车架侧板 / 顶板），中间履带不再孤立
        var ties = [];
        var ti = 0;
        for (var k in [-1, 1])
        {
            for (var yt in [-420, 0, 420])
            {
                ties = append(ties, boxMM(context, id + ("tie" ~ ti), k * (P_trk_xc - P_trk_w / 2), k * (P_trk_w / 2), yt - 40, yt + 40, 40, P_trk_h));
                ti += 1;
            }
        }
        paint(context, qUnion(ties), "B2_base_track_tie", C_FRAME);
        var colR = undefined;
        for (var k in [-1, 1])
        {
            const t = (k > 0) ? "_R" : "_L";
            const cl = makeColumn(context, id + ("col" ~ t), k);
            paint(context, cl.col, "B2_base_column" ~ t, C_FRAME);
            paint(context, cl.brace, "B2_base_brace" ~ t, C_FRAME);
            paint(context, cl.rail, "B2_base_rail" ~ t, C_DRIVE);
            paint(context, cl.chain, "B2_base_liftchain" ~ t, C_DRIVE);
            paint(context, cl.lsup, "B2_base_lift_tensioner" ~ t, C_FRAME);
            paint(context, cl.ldrv, "B2_base_lift_drive" ~ t, C_DRIVE);
            if (k > 0)
            {
                colR = cl.col;
            }
        }
        paint(context, makePortal(context, id + "portal"), "B2_base_portal", C_FRAME);   // 细节遍 v2：柱顶门架
        const dk = makeDeck(context, id + "deck");
        paint(context, dk.body, "B2_base_deck_frame", C_FRAME);
        paint(context, dk.belt, "B2_base_deck_belt", C_RUBBER);
        paint(context, dk.rollers, "B2_base_deck_rollers", C_DRIVE);
        paint(context, dk.rails, "B2_base_deck_guide", C_FRAME);
        paint(context, dk.stops, "B2_base_J18_stop", C_DRIVE);
        const rear = makeRearEquipment(context, id + "rear");
        paint(context, rear.bat, "B2_base_rearbox", C_DRIVE);
        paint(context, rear.ctl, "B2_base_controlbox", C_DRIVE);
        // J18 过渡带鼻口滑动：与 MC_J18_bridge 同一点（原点），轴沿 +Y
        connector(context, id + "mcJ18", qNthElement(dk.rails, 0), "MC_J18_base", v(0, 0, 0), vector(0, 1, 0));
        // J07 升降：与 MC_J07_lift 同一点，+Z
        connector(context, id + "mcJ07", colR, "MC_J07_base", v(0, P_bm_y0, P_zb_rcv), vector(0, 0, 1));
        if (definition.report)
        {
            printReport(context, id, "B2 base");
        }
    }, { report : false });
