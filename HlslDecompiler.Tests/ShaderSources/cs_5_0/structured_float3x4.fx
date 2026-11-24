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
	float4 t1 = pos[sv_dispatchthreadid.x];
	float3 t2 = t1.xyz;
	float3 t3 = transpose(inst[t0].m)[0].yxz;
	float3 t4 = transpose(inst[t0].m)[1].xzy;
	float3 t5 = transpose(inst[t0].m)[2];
	o[sv_dispatchthreadid.x] = float4((dot(float3(t3.y, t4.x, t5.x), t2) + transpose(inst[t0].m)[3].x * t1.w) * inst[t0].tint.x, (dot(float3(t3.x, t4.z, t5.y), t2) + transpose(inst[t0].m)[3].y * t1.w) * inst[t0].tint.y, (dot(float3(t3.z, t4.y, t5.z), t2) + transpose(inst[t0].m)[3].z * t1.w) * inst[t0].tint.z, inst[t0].tint.w);
}
