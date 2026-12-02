StructuredBuffer<double3> lengths : register(t0);
StructuredBuffer<double4> spans : register(t1);
RWStructuredBuffer<float2> result : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double t0 = lengths[sv_dispatchthreadid.x].z;
	double2 t1 = spans[sv_dispatchthreadid.x].zw;
	result[sv_dispatchthreadid.x] = float2((float)(t0 + t1.x), (float)t1.y);
}
