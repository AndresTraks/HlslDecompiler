ps_2_0
dcl t0.xy
dcl_2d s0
add r0.xy, t0.xy, c1.xy
add r1.xy, t0.xy, c0.xy
add r2.xy, t0.xy, c2.xy
add r3.xy, t0.xy, c3.xy
add r4.xy, t0.xy, c4.xy
add r5.xy, t0.xy, c5.xy
texld r0, r0.xy, s0
texld r1, r1.xy, s0
texld r2, r2.xy, s0
texld r3, r3.xy, s0
texld r4, r4.xy, s0
texld r5, r5.xy, s0
mul r0, r0, c1.w
mad r0, r1, c0.w, r0
mad r0, r2, c2.w, r0
mad r0, r3, c3.w, r0
mad r0, r4, c4.w, r0
mad r0, r5, c5.w, r0
mov oC0, r0
