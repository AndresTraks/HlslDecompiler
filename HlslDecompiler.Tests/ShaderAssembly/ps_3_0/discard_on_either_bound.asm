ps_3_0
def c1, 0.125, 0.5, 0, 0
def c2, 0, 1, 0, -1
dcl_texcoord v0.xy
dcl vPos.xy
dcl_2d s0
add r0.xy, -c0.xy, vPos.xy
cmp r0.xy, r0.xy, c2.xx, c2.yy
add r0.x, r0.y, r0.x
cmp r0, -r0.x, c2.z, c2.w
texkill r0
mul r0.xy, c1.xx, vPos.xy
frc r0.zw, r0.xy
add r0.xy, -r0.zw, r0.xy
add r0.x, r0.y, r0.x
mul r0.y, r0.x, c1.y
frc r0.y, r0_abs.y
cmp r0.x, r0.x, r0.y, -r0.y
texld r1, v0.xy, s0
add r0.x, r0.x, c1.y
mul oC0, r0.x, r1
