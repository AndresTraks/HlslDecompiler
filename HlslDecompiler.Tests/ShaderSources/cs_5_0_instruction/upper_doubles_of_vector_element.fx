StructuredBuffer<double3> lengths : register(t0);
StructuredBuffer<double4> spans : register(t1);
RWStructuredBuffer<float2> result : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double d0;
	float4 r1;
	double2 d1;
	d0 = lengths[sv_dispatchthreadid.x].z;
	d1 = spans[sv_dispatchthreadid.x].zw;
	d0 = d0 + d1.x;
	r1.y = (float)d1.y;
	r1.x = (float)d0;
	result[sv_dispatchthreadid.x] = r1.xy;
}
