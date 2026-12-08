xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=1
dcl_texcoord0 r0.xy
/*    0.0 */       alloc colors
/*    0.1 */       exece
/*    1   */          mul r1, r0.yyyy, c2
/*    2   */          mad oC0, r0.xxxx, c0, r1
