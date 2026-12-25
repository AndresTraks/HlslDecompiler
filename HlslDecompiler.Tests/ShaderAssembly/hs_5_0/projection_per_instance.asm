hs_5_0
hs_decls
dcl_input_control_point_count 3
dcl_output_control_point_count 3
dcl_tessellator_domain domain_tri
dcl_tessellator_partitioning partitioning_fractional_odd
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
hs_fork_phase
dcl_hs_fork_phase_instance_count 3
dcl_input vForkInstanceID
dcl_input vicp[3][0].xyz
dcl_output_siv o0.x, finalTriUeq0EdgeTessFactor
dcl_output_siv o1.x, finalTriVeq0EdgeTessFactor
dcl_output_siv o2.x, finalTriWeq0EdgeTessFactor
dcl_temps 3
dcl_indexrange o0 3
iadd r0.xy, vForkInstanceID.xx, l(1, 2, 0, 0)
udiv null, r0.xy, r0.xy, l(3, 3, 0, 0)
mov r1.xyz, vicp[r0.x][0].xyz
mov r0.xyz, vicp[r0.y][0].xyz
mov r1.w, l(1)
dp4 r2.x, r1, cb0[0]
dp4 r2.y, r1, cb0[1]
dp4 r2.z, r1, cb0[2]
dp4 r1.x, r1, cb0[3]
div r1.xyz, r2.xyz, r1.xxx
mov r0.w, l(1)
dp4 r2.x, r0, cb0[0]
dp4 r2.y, r0, cb0[1]
dp4 r2.z, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
div r0.xyz, r2.xyz, r0.xxx
add r0.xyz, -r0.xyz, r1.xyz
dp3 r0.x, r0.xyz, r0.xyz
sqrt r0.x, r0.x
mul r0.x, r0.x, cb0[4].x
max r0.x, r0.x, l(1)
min r0.x, r0.x, cb0[4].y
mov r0.y, vForkInstanceID.x
mov o[r0.y].x, r0.x
ret
hs_join_phase
dcl_input vpc0.x
dcl_input vpc1.x
dcl_input vpc2.x
dcl_output_siv o3.x, finalTriInsideTessFactor
dcl_temps 1
add r0.x, vpc0.x, vpc1.x
add r0.x, r0.x, vpc2.x
mul o3.x, r0.x, l(0.333333343)
ret
