ps_2_0
def c2, -0.5, 0, 1.5, -0.5
def c3, 0.25, 0, 0, 0
dcl t0.xy
dcl_2d s0
mov r0.xzw, c2.xzw
mad r1.xy, c0.xy, r0.xx, t0.xy
mad r0.xy, c0.xy, r0.zx, t0.xy
mad r2.xy, c0.xy, r0.wz, t0.xy
mad r3.xy, c0.xy, r0.zz, t0.xy
texld r1, r1.xy, s0
texld r0, r0.xy, s0
texld r2, r2.xy, s0
texld r3, r3.xy, s0
add r1, r1, -c1.x
max r4, r1, c2.y
add r0, r0, -c1.x
max r1, r0, c2.y
add r0, r1, r4
add r1, r2, -c1.x
max r2, r1, c2.y
add r0, r0, r2
add r1, r3, -c1.x
max r2, r1, c2.y
add r0, r0, r2
mul r0, r0, c3.x
mov oC0, r0
