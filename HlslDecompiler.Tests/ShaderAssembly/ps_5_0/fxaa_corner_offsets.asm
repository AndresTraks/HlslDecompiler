ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 4
sample_indexable(texture2d)(float,float,float,float) r0.xyz, v1.xyx, t0.xyz, s0
add r1.xy, v1.xy, -cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r1.xyz, r1.xyx, t0.xyz, s0
dp3 r0.w, r1.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
mad r1, cb0[0].xyxy, l(1, -1, -1, 1), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r2.xyz, r1.xyx, t0.xyz, s0
dp3 r1.x, r2.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
sample_indexable(texture2d)(float,float,float,float) r1.yzw, r1.wzz, t0.xyz, s0
dp3 r1.y, r1.yzw, l(0.298999995, 0.587000012, 0.114000000, 0)
add r1.zw, v1.xy, cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r2.xyz, r1.zwz, t0.xyz, s0
dp3 r1.z, r2.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
dp3 r1.w, r0.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
min r2.x, r0.w, r1.x
min r2.y, r1.z, r1.y
min r2.x, r2.y, r2.x
min r2.x, r1.w, r2.x
max r2.y, r0.w, r1.x
max r2.z, r1.z, r1.y
max r2.y, r2.z, r2.y
max r1.w, r1.w, r2.y
add r2.y, -r2.x, r1.w
mul r2.z, r1.w, l(0.125)
max r2.z, r2.z, l(0.0311999992)
lt r2.y, r2.y, r2.z
if_nz r2.y
mov o0.xyz, r0.xyz
mov o0.w, l(1)
ret
endif
add r0.xz, r0.ww, r1.xy
add r0.yw, r1.zz, r1.yx
add r0.y, -r0.y, r0.x
mov r3.x, -r0.y
add r3.y, -r0.w, r0.z
add r0.x, r1.y, r0.x
add r0.x, r1.z, r0.x
mul r0.x, r0.x, l(0.03125)
max r0.x, r0.x, l(0.0078125)
min r0.y, |r0.y|, |r3.y|
add r0.x, r0.x, r0.y
div r0.x, l(1, 1, 1, 1), r0.x
mul r0.xy, r0.xx, r3.xy
max r0.xy, r0.xy, l(-8, -8, 0, 0)
min r0.xy, r0.xy, l(8, 8, 0, 0)
mul r0.xy, r0.xy, cb0[0].xy
mad r3, r0.xyxy, l(-0.166666672, -0.166666672, 0.166666672, 0.166666672), v1.xyxy
sample_indexable(texture2d)(float,float,float,float) r1.xyz, r3.xyx, t0.xyz, s0
sample_indexable(texture2d)(float,float,float,float) r2.yzw, r3.wzz, t0.xyz, s0
add r1.xyz, r1.xyz, r2.yzw
mul r2.yzw, r1.xyz, l(0, 0.5, 0.5, 0.5)
mad r0.zw, -r0.xy, l(0, 0, 0.5, 0.5), v1.xy
sample_indexable(texture2d)(float,float,float,float) r3.xyz, r0.zwz, t0.xyz, s0
mad r0.xy, r0.xy, l(0.5, 0.5, 0, 0), v1.xy
sample_indexable(texture2d)(float,float,float,float) r0.xyz, r0.xyx, t0.xyz, s0
add r0.xyz, r0.xyz, r3.xyz
mul r0.xyz, r0.xyz, l(0.25, 0.25, 0.25, 0)
mad r0.xyz, r1.xyz, l(0.25, 0.25, 0.25, 0), r0.xyz
dp3 r0.w, r0.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
lt r1.x, r0.w, r2.x
lt r0.w, r1.w, r0.w
or r0.w, r0.w, r1.x
movc o0.xyz, r0.www, r2.yzw, r0.xyz
mov o0.w, l(1)
ret
