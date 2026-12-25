ps_3_0
def c10, 0, -1, 1, 0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, -c9.xy, v0.xy
texld r0, r0.xy, s0
mov r1.xy, c9.xy
mad r2, r1.xyxy, c10.xyzy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
mul r3, r3, c1.x
mad r0, r0, c0.x, r3
mad r0, r2, c2.x, r0
mad r2, r1.xyxy, c10.yxzx, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
mad r0, r3, c3.x, r0
texld r3, v0.xy, s0
mad r0, r3, c4.x, r0
mad r0, r2, c5.x, r0
mad r1, r1.xyxy, c10.yzxz, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
mad r0, r2, c6.x, r0
mad r0, r1, c7.x, r0
add r1.xy, c9.xy, v0.xy
texld r1, r1.xy, s0
mad oC0, r1, c8.x, r0
