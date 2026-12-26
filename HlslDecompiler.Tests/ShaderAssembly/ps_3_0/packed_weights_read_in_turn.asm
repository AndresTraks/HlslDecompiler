ps_3_0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, c1.xy, v0.xy
texld r0, r0.xy, s0
mul r0, r0, c8.y
add r1.xy, c0.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c8.x, r0
add r1.xy, c2.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c8.z, r0
add r1.xy, c3.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c8.w, r0
add r1.xy, c4.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c9.x, r0
add r1.xy, c5.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c9.y, r0
add r1.xy, c6.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c9.z, r0
add r1.xy, c7.xy, v0.xy
texld r1, r1.xy, s0
mad oC0, r1, c9.w, r0
