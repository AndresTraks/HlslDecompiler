ps_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2d (uint,uint,uint,uint) t0
dcl_input_ps_siv linear noperspective v0.xy, position
dcl_output o0
dcl_temps 1
ftoi r0.xy, v0.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(uint,uint,uint,uint) r0.x, r0.x, t0.x
firstbit_hi r0.y, r0.x
iadd r0.y, -r0.y, l(31)
itof r0.y, r0.y
mul r0.y, r0.y, l(0.0322580636)
movc o0.y, r0.x, r0.y, l(-0.0322580636)
bfrev r0.y, r0.x
ushr r0.y, r0.y, l(24)
utof r0.y, r0.y
mul o0.w, r0.y, l(0.00392156886)
countbits r0.y, r0.x
firstbit_lo r0.x, r0.x
itof r0.x, r0.x
mul o0.z, r0.x, l(0.0322580636)
utof r0.x, r0.y
mul o0.x, r0.x, l(0.03125)
ret
