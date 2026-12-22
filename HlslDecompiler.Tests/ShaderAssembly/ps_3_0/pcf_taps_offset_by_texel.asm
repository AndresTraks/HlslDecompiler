ps_3_0
def c1, -1, 0, 1, 0.25
dcl_texcoord v0
dcl_color v1
dcl_2d s0
mov r0.xyz, c1.xyz
mad r1, c0.x, r0.xxyy, v0
texldp r1, r1, s0
mad r2, c0.x, r0.zxyy, v0
texldp r2, r2, s0
add r0.w, r1.x, r2.x
mad r1, c0.x, r0.xzyy, v0
texldp r1, r1, s0
add r0.x, r0.w, r1.x
mad r1, c0.x, r0.zzyy, v0
texldp r1, r1, s0
add r0.x, r0.x, r1.x
mul r0.x, r0.x, c1.w
mul oC0, r0.x, v1
