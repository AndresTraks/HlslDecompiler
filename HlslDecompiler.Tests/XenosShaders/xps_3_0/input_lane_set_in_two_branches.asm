xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=1
def c0, 0, 0, 0, 0
def c1, 2, 3, 0, 0
def c2, 0, 0, 0, 0
def c3, 0, 0, 0, 0
dcl_texcoord0 r0.xyz
/*    0.0 */       exec    // PredicateClean=false
/*    3   */          setp_gt r0._, r0.z
/*    0.1 */  (p0) exec
/*    4   */     (p0) mul r0.___w, r0.xxxx, c1.xxxx
/*    1.0 */       exec    // PredicateClean=false
/*    5   */          setp_ge r0._, -r0.z
/*    1.1 */  (p0) exec
/*    6   */     (p0) mul r0.___w, r0.yyyy, c1.yyyy
/*    2.0 */       alloc colors
/*    2.1 */       exece
/*    7   */          mul oC0, r0.wwww, r0.xyzz
