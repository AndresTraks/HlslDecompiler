cbuffer Pick : register(b0)
{
	uint t;
	uint s;
	uint b;
	uint c;
};

SamplerState samplers[4] : register(s0, space1);
Texture2D textures[8] : register(t0, space1);
ByteAddressBuffer raws[2] : register(t0, space2);
RWStructuredBuffer<float4> results[3] : register(u0, space1);
RWByteAddressBuffer counters[2] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint2 t0;
	textures[t].GetDimensions(t0.x, t0.y);
	uint t1 = raws[b].Load(sv_dispatchthreadid.x * 4);
	float4 t2 = textures[t + 1].Gather(samplers[s], (float2)uint2(sv_dispatchthreadid.x % t0.x, sv_dispatchthreadid.x / t0.x) / (float2)t0);
	results[c][sv_dispatchthreadid.x] = asfloat(t1) * t2;
	counters[c & 1].InterlockedAdd(0, 1);
}
