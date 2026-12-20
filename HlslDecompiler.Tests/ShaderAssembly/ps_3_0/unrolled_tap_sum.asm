ps_3_0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, c1.xy, v0.xy
texld r0, r0.xy, s0
mul r0, r0, c1.z
add r1.xy, c0.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c0.z, r0
add r1.xy, c2.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c2.z, r0
add r1.xy, c3.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c3.z, r0
add r1.xy, c4.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c4.z, r0
add r1.xy, c5.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c5.z, r0
add r1.xy, c6.xy, v0.xy
texld r1, r1.xy, s0
mad r0, r1, c6.z, r0
add r1.xy, c7.xy, v0.xy
texld r1, r1.xy, s0
mad oC0, r1, c7.z, r0
