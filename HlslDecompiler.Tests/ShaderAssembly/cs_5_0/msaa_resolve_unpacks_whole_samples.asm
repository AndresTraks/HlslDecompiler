cs_5_0
dcl_globalFlags refactoringAllowed
dcl_resource_texture2dms(4) (uint,uint,uint,uint) t0
dcl_uav_typed_texture2d (uint,uint,uint,uint) u0
dcl_input vThreadID.xy
dcl_temps 4
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ldms_indexable(texture2dms)(uint,uint,uint,uint) r1.x, r0.x, t0.x, l(1)
and r1.y, r1.x, l(1023)
utof r2.x, r1.y
ubfe r1.yz, l(0, 10, 10, 0), l(0, 10, 20, 0), r1.xx
ushr r1.x, r1.x, l(30)
utof r2.yzw, r1.yzx
mul r1, r2, l(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343)
ldms_indexable(texture2dms)(uint,uint,uint,uint) r2.x, r0.x, t0.x, l(0)
and r2.y, r2.x, l(1023)
utof r3.x, r2.y
ubfe r2.yz, l(0, 10, 10, 0), l(0, 10, 20, 0), r2.xx
ushr r2.x, r2.x, l(30)
utof r3.yzw, r2.yzx
mad r1, r3, l(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343), r1
ldms_indexable(texture2dms)(uint,uint,uint,uint) r2.x, r0.x, t0.x, l(2)
ldms_indexable(texture2dms)(uint,uint,uint,uint) r0.x, r0.x, t0.x, l(3)
and r0.y, r2.x, l(1023)
utof r3.x, r0.y
ubfe r0.yz, l(0, 10, 10, 0), l(0, 10, 20, 0), r2.xx
ushr r0.w, r2.x, l(30)
utof r3.yzw, r0.yzw
mad r1, r3, l(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343), r1
and r0.y, r0.x, l(1023)
utof r2.x, r0.y
ubfe r0.yz, l(0, 10, 10, 0), l(0, 10, 20, 0), r0.xx
ushr r0.x, r0.x, l(30)
utof r2.yzw, r0.yzx
mad r0, r2, l(0.000977517106, 0.000977517106, 0.000977517106, 0.333333343), r1
mad r0, r0, l(255.75, 255.75, 255.75, 0.75), l(0.5, 0.5, 0.5, 0.5)
ftou r0, r0
imad r0.x, r0.y, l(1024), r0.x
imad r0.x, r0.z, l(1048576), r0.x
imad r0.x, r0.w, l(1073741824), r0.x
store_uav_typed u0, vThreadID.xyyy, r0.x
ret
