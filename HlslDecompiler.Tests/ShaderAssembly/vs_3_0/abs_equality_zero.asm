vs_3_0
dcl_texcoord v0
dcl_2d s0
dcl_position o0
frc r0.xy, c0.yx
add r0.xy, -r0.xy, c0.yx
if_ge -r0_abs.y, r0_abs.y
texldl r1, v0, s0
mov o0.yz, r1.xy
else
mov o0.yz, v0.yx
endif
frc r0.y, v0.x
add r0.y, -r0.y, v0.x
sge r0.xy, -r0_abs.xy, r0_abs.xy
add r0.zw, -v0.wx, v0.zw
mad o0.x, r0.y, r0.z, v0.w
mad o0.w, r0.x, r0.w, v0.x
