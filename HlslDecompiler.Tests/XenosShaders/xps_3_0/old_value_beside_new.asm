xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=1
def c252, 0, 0, 0, 0
def c253, 0, 0, 0, 0
def c254, 0, 0, 0, 0
def c255, 0.5, 0, 1, 0.0625
dcl_texcoord0 r0.xy
/*    0.0 */       exec
/*    4   */          mad r1._yz_, -c0.yyxx, c0.zzzz, r0.xxyy
/*    5   */          max r1.x___, c0.zzzz, c0.zzzz
              +       maxs r1.___w, c255.ww
/*    0.1 */       loop i31, L5
                label L2
/*    1.0 */       exec
/*    6   */          tfetch2D r0.___x, r1.yzx, tf0, FetchValidOnly=false
/*    7   */          serialize
                      max r0.__z_, r1.wwww, r1.wwww
              +       subsc r1._y__, c255.z, r1.x
/*    8   */          add r0.___w, r1.yyyy, -r0.wwww
/*    9   */          sgt r0.___w, r0.wwww, c255.yyyy
              +       mulsc r1.___w, c255.x, r0.z
/*   10   */          mad r0.__z_, r0.wwww, r0.zzzz, r1.xxxx
/*   11   */          add r1.x___, r0.zzzz, -r1.wwww
/*    1.1 */       exec
/*   12   */          mad r1._yz_, r1.xxxx, -c0.yyxx, r0.xxyy
/*    2.0 */       endloop i31, L2
                label L5
/*    2.1 */       alloc colors
/*    3.0 */       exece
/*   13   */          max oC0, r1.yzxw, r1.yzxw
/*    3.1 */       cnop
