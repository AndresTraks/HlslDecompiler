xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=2
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 1, 0, 0, 0
dcl_texcoord0 r0.xy
/*    0.0 */       exec
/*    5   */          tfetch2D r1.xyz_, r0.yxy, tf0
/*    6   */          tfetch2D r2, r0.xyx, tf0
/*    0.1 */       alloc colors
/*    1.0 */       exec    // PredicateClean=false
/*    7   */          cndgt r0._yzw, r0.xxxx, r1.zzyx, r2.zzyx
/*    8   */          cndgt r0.x___, r0.xxxx, c255.xxxx, r2.wwww
/*    9   */          setp_ge r0._, r0.x
/*    1.1 */ (!p0) jmp L7
/*    2.0 */  (p0) exec
/*   10   */     (p0) add r2.xyz_, c1.yxzz, c255.xxxx
/*   11   */     (p0) add r1.xyz_, r0.yzww, c1.zxyy
/*   12   */     (p0) add r0.xyz_, r2.zyxx, r0.yzww
/*   13   */     (p0) cndgt r0.xyz_, -r1.yzxx, r0.yzxx, r1.yzxx
/*   14   */     (p0) add r1.xy__, r0.yyyy, c255.xyyy
/*   15   */     (p0) add r1.xy__, r1.yxxx, -c0.yyyy
/*    2.1 */  (p0) exec
/*   16   */     (p0) cndgt r0.___w, -r1.xxxx, r1.yyyy, r1.xxxx
/*    3.0 */  (p0) jmp L8
                label L7
/*    3.1 */ (!p0) exec
/*   17   */    (!p0) sgt r0, -r_abs[0].xxxx, c255.yyyy
                label L8
/*    4.0 */       exece
/*   18   */          max oC0, r0, r0
/*    4.1 */       cnop
