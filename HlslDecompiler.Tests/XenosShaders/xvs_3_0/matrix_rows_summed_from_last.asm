xvs_3_0
config AutoSerialize=false
config AutoResource=false
config VsMaxReg=2
config VsResource=1
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 1, 0, 0, 0
dcl_index r0.x
/*    0.0 */       exec
/*    3   */          vfetch r2.xyz_, r0.x, position0
/*    4   */          vfetch r1.xyz_, r0.x, position1
/*    5   */          vfetch r0._w__, r0.x, texcoord0
/*    0.1 */       alloc position
/*    1.0 */       exec
/*    6   */          add r1.xyz_, r2.xyzz, r1.xyzz
              +       addsc r0.x___, c255.x, r0.y
/*    7   */          mul r0, r0.xxxx, c43.xwzy
/*    8   */          mad r0, r1.zzzz, c42.xwzy, r0
/*    9   */          mad r0, r1.yyyy, c41.xzyw, r0.xzwy
/*   10   */          mad oPos, r1.xxxx, c40, r0.xzyw
/*    1.1 */       alloc interpolators
/*    2.0 */       exece
/*    2.1 */       cnop
