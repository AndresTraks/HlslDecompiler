struct I
{
	float3x4 m;
	float4 tint;
};

StructuredBuffer<I> inst : register(t0);
StructuredBuffer<float4> pos : register(t1);
RWStructuredBuffer<float4> o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x >> 2;
	float3 t1 = mul(inst[t0].m, pos[sv_dispatchthreadid.x]);
	o[sv_dispatchthreadid.x] = float4(t1 * inst[t0].tint.xyz, inst[t0].tint.w);
}
