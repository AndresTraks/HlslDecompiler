xps_3_0
config AutoSerialize=false
config AutoResource=false
config PsMaxReg=1
dcl_texcoord0 r0.xy
/*    0.0 */       exec
/*    6   */          sgts r0.__z_, -r_abs[0].x
/*    0.1 */       loop i31, L4
                label L2
/*    1.0 */       exec
/*    7   */          addsc r0.__z_, c0.x, r0.z
/*    1.1 */       endloop i31, L2
                label L4
/*    2.0 */       exec
/*    8   */          max r1.xy__, r0.xyyy, r0.xyyy
/*    2.1 */       loop i30, L8
                label L6
/*    3.0 */       exec
/*    9   */          tfetch2D r0.___x, r1.xyx, tf0, FetchValidOnly=false
/*   10   */          serialize
                      add r0.__z_, r0.wwww, r0.zzzz
/*   11   */          mad r1.xy__, r0.zzzz, -c0.yxxx, r0.xyyy
/*    3.1 */       endloop i30, L6
                label L8
/*    4.0 */       exec
/*   12   */          tfetch2D r0, r1.xyx, tf0
/*    4.1 */       alloc colors
/*    5.0 */       exece
/*   13   */          max oC0, r0, r0
/*    5.1 */       cnop
