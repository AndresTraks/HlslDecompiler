xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=2
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 1, 0, -20, 0
dcl_texcoord0 r0.xy
/*    0.0 */       exec    // PredicateClean=false
/*    3   */          sge r0.___w, c41.zzzz, r0.xxxx
/*    4   */          sgt r1, -r_abs[0].xxxx, c255.yyyy
              +       seqs r0.__z_, r0.w
/*    5   */          setp_eq_push r0.__z_, c255.yyyy, r0.zzzz
/*    6   */     (p0) tfetch2D r1.yxzw, r0.xyx, tf1
/*    7   */          serialize
                 (p0) sge r2.x___, c41.wwww, r0.xxxx
/*    8   */          setp_ne_push r0.__z_, r0.zzzz, r2.xxxx
/*    0.1 */  (p0) exec
/*    9   */     (p0) maxs r1.___w, c255.xx
/*   10   */     (p0) tfetch2D r1.xyz_, r0.xyx, tf0
/*    1.0 */       alloc colors
/*    1.1 */       exec    // PredicateClean=false
/*   11   */          setp_inv r0.__z_, r0.z
/*   12   */     (p0) cndge r1.___w, r1.xxxx, r1.wwww, c255.zzzz
/*   13   */          setp_ne_push r0.x___, c255.yyyy, r0.wwww
/*   14   */          setp_ge_push r0._, r0.xxxx, r1.wwww
/*   15   */     (p0) add r0.xyz_, c30.zxyy, c255.xxxx
/*   16   */     (p0) add r2.xyz_, r1.yxzz, c30.xyzz
/*    2.0 */       exece
/*   17   */     (p0) add r0.xyz_, r0.zyxx, r1.xyzz
/*   18   */     (p0) cndge r1.xyz_, r2.yxzz, r2.yxzz, r0.xyzz
/*   19   */     (p0) add r0.xy__, r1.xxxx, c255.xyyy
/*   20   */     (p0) add r0.xy__, r0.yxxx, -c44.yyyy
/*   21   */     (p0) cndge r1.___w, r0.xxxx, r0.xxxx, r0.yyyy
/*   22   */          max oC0, r1.yxzw, r1.yxzw
/*    2.1 */       cnop
