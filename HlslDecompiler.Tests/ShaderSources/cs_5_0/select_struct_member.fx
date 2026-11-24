struct E
{
	uint bits;
	float w;
};

StructuredBuffer<float4> a : register(t0);
RWStructuredBuffer<E> o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = a[sv_dispatchthreadid.x].xyz;
	o[sv_dispatchthreadid.x].bits = t0.x > 0.5 ? asint(t0.y) : (uint)(100 * t0.z);
	o[sv_dispatchthreadid.x].w = a[sv_dispatchthreadid.x].w;
}
