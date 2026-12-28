ps_3_0
def c1, 0, 3, 4, 0
def c2, 0, 1, 2, 0
dcl_texcoord v0.xy
dcl_2d s0
texld r0, v0.xy, s0
mov r1.xy, c0.xy
mad r2, r1.xyxy, -c2.xyxz, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
max r4, r0, r3
max r0, r4, r2
mad r1, r1.xyxy, -c1.xyxz, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
max r3, r0, r2
max oC0, r3, r1
