StructuredBuffer<float2x3> columns : register(t0);
RWStructuredBuffer<float2x3> stored : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	float3 r1;
	r0.xyz = columns[sv_dispatchthreadid.x]._m00_m10_m01;
	r1 = columns[sv_dispatchthreadid.x]._m11_m02_m12;
	r0.w = r1.y;
	r1.xy = r1.xz + r1.xz;
	r0 = r0 + r0;
	r1.z = r0.w;
	r0.w = r1.x;
	stored[sv_dispatchthreadid.x]._m00_m10_m01_m11 = r0;
	stored[sv_dispatchthreadid.x]._m02_m12 = r1.zy;
}
