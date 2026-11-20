ps_3_0
dcl_texcoord v0
dcl_texcoord1 v1.xy
dcl_texcoord2 v2.w
dcl_texcoord3 v3
dcl_2d s0
texld r0, v1.xy, s0
mov r1, v0
mad oC0, r0, r1, v3
mul oC1, c0, v2.w
