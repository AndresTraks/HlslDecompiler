ps_3_0
def c4, 1, 0, 0, 0
dcl_texcoord v0.xy
dcl_2d s0
add r0.xy, c0.xy, v0.xy
texld r0, r0.xy, s0
mov r0.x, c4.x
mad_sat r0.y, r0.w, -c0.w, r0.x
add r0.zw, c1.xy, v0.xy
texld r1, r0.zw, s0
mad_sat r0.z, r1.w, -c1.w, r0.x
mul r0.y, r0.z, r0.y
add r0.zw, c2.xy, v0.xy
texld r1, r0.zw, s0
mad_sat r0.z, r1.w, -c2.w, r0.x
mul r0.y, r0.z, r0.y
add r0.zw, c3.xy, v0.xy
texld r1, r0.zw, s0
mad_sat r0.x, r1.w, -c3.w, r0.x
mul oC0, r0.x, r0.y
