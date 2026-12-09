xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=4
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 1, 0, 0, 0
dcl_texcoord0 r0.xyz
dcl_texcoord1 r1.xyz
/*    0.0 */       exec
/*    5   */          dp3 r0.___w, r0.zxyy, r0.zxyy
/*    6   */          sgt r2, -r_abs[0].xxxx, c255.yyyy
              +       rsq r0.___w, r_abs[0].w
/*    7   */          mul r0.x_zw, r0.wwww, r0.xyyz
/*    0.1 */       loop i31, L7
                label L2
/*    1.0 */       exec    // PredicateClean=false
/*    8   */          setp_ne r0._, r2.y
/*    1.1 */  (p0) exec
/*    9   */     (p0) sge r0._y__, r2.yyyy, c255.xxxx
/*   10   */     (p0) mul r3.xyz_, r0.yyyy, -c5.xyzz
/*    2.0 */       exec    // PredicateClean=false
/*   11   */    (!p0) max r3.xyz_, -c4.xyzz, -c4.xyzz
/*   12   */          add r4.xyz_, r3.xyzz, r1.xyzz
/*   13   */          dp3 r3.___w, r4.zxyy, r4.zxyy
              +       sgts r0._y__, -r_abs[0].x
/*   14   */          dp3 r1.___w, r0.xzww, r3.zxyy
              +       rsq r3.x___, r_abs[3].w
/*   15   */          mul r3.xyz_, r4.zxyy, r3.xxxx
              +       setp_gt r0._, r1.w
/*   16   */     (p0) dp3_sat r0._y__, r3.zxyy, r0.wxzz
/*    2.1 */       exec
/*   17   */     (p0) log r0._y__, r0.y
/*   18   */     (p0) mulsc r0._y__, c7.x, r0.y
/*   19   */     (p0) exp r0._y__, r0.y
/*   20   */          addsc r2._y__, c255.x, r2.y
/*   21   */          mad r2.x_zw, r0.yyyy, c6.xyyz, r2.xzzw
/*    3.0 */       endloop i31, L2
                label L7
/*    3.1 */       alloc colors
/*    4.0 */       exece
/*   22   */          add oC0.xyz1, r2.xzww, r0.xzww
/*    4.1 */       cnop
