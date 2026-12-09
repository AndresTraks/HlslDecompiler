xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=2
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 1, 0, 0, 0
dcl_texcoord0 r0.xy
/*    0.0 */       exec    // PredicateClean=false
/*    3   */          sge r0.__z_, c7.zzzz, r0.xxxx
/*    4   */          sgt r1, -r_abs[0].xxxx, c255.yyyy
              +       seqs r0.___w, r0.z
/*    5   */          setp_eq r0._, r0.w
/*    6   */     (p0) tfetch2D r1.yxzw, r0.xyx, tf1
/*    7   */          serialize
                 (p0) sge r0.___w, c7.wwww, r0.xxxx
/*    8   */     (p0) setp_ne r0._, r0.w
/*    0.1 */  (p0) exec
/*    9   */     (p0) tfetch2D r1.xyz_, r0.xyx, tf0
/*    1.0 */       alloc colors
/*    1.1 */       exec    // PredicateClean=false
/*   10   */     (p0) maxs r1.___w, c255.xx
/*   11   */          setp_ne_push r0.x___, c255.yyyy, r0.zzzz
/*   12   */          setp_ge_push r0.x___, r0.xxxx, r1.wwww
/*   13   */     (p0) add r0._yzw, c3.zzxy, c255.xxxx
/*   14   */     (p0) add r2.xyz_, r1.yxzz, c3.xyzz
/*   15   */     (p0) add r0._yzw, r0.wwzy, r1.xxyz
/*    2.0 */       exec    // PredicateClean=false
/*   16   */     (p0) cndge r1.xyz_, r2.yxzz, r2.yxzz, r0.yzww
/*   17   */     (p0) add r0._yz_, r1.xxxx, c255.xxyy
/*   18   */     (p0) add r0._yz_, r0.zzyy, -c12.yyyy
/*   19   */     (p0) cndge r1.___w, r0.yyyy, r0.yyyy, r0.zzzz
/*   20   */          setp_pop r0.x___, r0.x
/*   21   */          setp_inv r0.x___, r0.x
/*    2.1 */       exece
/*   22   */     (p0) sgt r1, -r_abs[0].xxxx, c255.yyyy
/*   23   */          max oC0, r1.yxzw, r1.yxzw
