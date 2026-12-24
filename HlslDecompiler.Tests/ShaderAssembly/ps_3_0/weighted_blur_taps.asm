ps_3_0
def c6, 1, 0, 2, 0
def c7, 3, 0, 4, 0
dcl_texcoord v0.xy
dcl_2d s0
texld r0, v0.xy, s0
mov r1.x, c5.x
mad r2, r1.x, c6.xyzy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
mul r3, r3, c1.x
mad r0, r0, c0.x, r3
mad r3, r1.x, -c6.xyzy, v0.xyxy
texld r4, r3.xy, s0
texld r3, r3.zw, s0
mad r0, r4, c1.x, r0
mad r0, r2, c2.x, r0
mad r0, r3, c2.x, r0
mad r2, r1.x, c7.xyzy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
mad r0, r3, c3.x, r0
mad r1, r1.x, -c7.xyzy, v0.xyxy
texld r3, r1.xy, s0
texld r1, r1.zw, s0
mad r0, r3, c3.x, r0
mad r0, r2, c4.x, r0
mad oC0, r1, c4.x, r0
