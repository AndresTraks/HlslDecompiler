ps_3_0
def c2, 2, 3, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, c0.xy, v0.xy
texld r0, r0.xy, s0
mul r0, r0, c1.y
texld r1, v0.xy, s0
mad r0, c1.x, r1, r0
mov r1.xy, c0.xy
mad r1.zw, r1.xy, c2.xx, v0.xy
texld r2, r1.zw, s0
mad r0, c1.z, r2, r0
mad r1.xy, r1.xy, c2.yy, v0.xy
texld r1, r1.xy, s0
mad oC0, c1.w, r1, r0
