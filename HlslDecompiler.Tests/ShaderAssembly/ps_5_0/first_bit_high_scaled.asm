ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (uint,uint,uint,uint) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 1
f32tof16 r0.xy, v0.xy
ubfe r0.z, l(16), l(0), r0.y
imad r0.x, r0.y, l(65536), r0.x
f16tof32 r0.xy, r0.xz
add o0.z, r0.x, r0.y
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(uint,uint,uint,uint) r0.x, r0.x, t0.x
firstbit_hi r0.y, r0.x
iadd r0.y, -r0.y, l(31)
utof r0.y, r0.y
mul r0.y, r0.y, l(0.03125)
movc o0.w, r0.x, r0.y, l(134217728)
countbits r0.y, r0.x
bfrev r0.x, r0.x
utof r0.x, r0.x
mul o0.y, r0.x, l(0.000000000232830644)
utof r0.x, r0.y
mul o0.x, r0.x, l(0.03125)
ret
