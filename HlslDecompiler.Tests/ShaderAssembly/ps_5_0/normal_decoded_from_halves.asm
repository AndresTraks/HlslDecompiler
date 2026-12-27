ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (uint,uint,uint,uint) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 2
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(uint,uint,uint,uint) r0.xy, r0.xy, t0.xy
ushr r0.z, r0.x, l(16)
f16tof32 r1.xy, r0.xz
dp2 r0.x, r1.xy, r1.xy
add r0.x, -r0.x, l(1)
max r0.x, r0.x, l(0)
sqrt r1.z, r0.x
mad o0.xyz, r1.xyz, l(0.5, 0.5, 0.5, 0), l(0.5, 0.5, 0.5, 0)
and r0.x, r0.y, l(255)
ubfe r0.y, l(8), l(8), r0.y
utof r0.xy, r0.xy
mad r0.y, -r0.y, l(0.00392156886), l(1)
mul r0.x, r0.x, l(0.00392156886)
mul o0.w, r0.y, r0.x
ret
