xvs_3_0
config AutoSerialize=false
config AutoResource=false
config VsMaxReg=1
config VsResource=1
dcl_index r0.x
/*    0.0 */       exec
/*    3   */          vfetch r0.xyz_, r0.x, position0
/*    0.1 */       alloc position
/*    1.0 */       exec
/*    4   */          add r1, -r0.xyzz, c0
/*    5   */          add r0, -r0.xyzz, c4
/*    6   */          mad r0, r0, c5, c8
/*    7   */          mad oPos, r1, c1, r0
/*    1.1 */       alloc interpolators
/*    2.0 */       exece
/*    2.1 */       cnop
