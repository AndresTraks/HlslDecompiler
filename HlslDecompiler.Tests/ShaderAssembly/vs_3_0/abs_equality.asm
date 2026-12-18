vs_3_0
dcl_texcoord v0
dcl_2d s0
dcl_position o0
abs r0.xy, c0.xy
sge r0.y, -r0.y, r0.y
if_ge -r0.x, r0.x
texldl r1, v0, s0
mov o0.yz, r1.xy
else
mov o0.yz, v0.yx
endif
sge r0.x, -v0_abs.x, v0_abs.x
add r0.zw, -v0.wx, v0.zw
mad o0.x, r0.x, r0.z, v0.w
mad o0.w, r0.y, r0.w, v0.x
