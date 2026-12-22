ps_4_0
dcl_constantbuffer CB0[3], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v0.zw
dcl_output o0
dcl_temps 3
add r0.xy, v0.xy, -cb0[0].xy
mad r0.xy, -cb0[0].zw, l(0.5, 0.5, 0, 0), r0.xy
mad r0.xy, -cb0[0].zw, l(0.5, 0.5, 0, 0), |r0.xy|
add r0.xy, r0.xy, cb0[2].yy
max r0.zw, r0.xy, l(0, 0, 0, 0)
max r0.x, r0.y, r0.x
min r0.x, r0.x, l(0)
dp2 r0.y, r0.zw, r0.zw
sqrt r0.y, r0.y
add r0.x, r0.x, r0.y
add r0.x, r0.x, -cb0[2].y
mad r0.y, cb0[2].x, l(0.5), r0.x
add_sat r0.x, -r0.x, l(0.5)
mad r0.y, cb0[2].x, l(0.5), -|r0.y|
add_sat r0.y, r0.y, l(0.5)
sample r1, v0.zwzz, t0, s0
mad r2.xyz, -r1.xyz, cb0[1].xyz, l(1, 1, 1, 0)
mul r1, r1, cb0[1]
mad o0.xyz, r0.yyy, r2.xyz, r1.xyz
mul o0.w, r0.x, r1.w
ret
