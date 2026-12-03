struct Element
{
	float a;
	int b;
	float2 c;
};

Texture2D tex;
StructuredBuffer<Element> elements : register(t1);
ByteAddressBuffer words : register(t2);
RWBuffer<float4> texels : register(u0);
RWStructuredBuffer<float4> output : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t7;
	int4 t0 = int4(asint(elements.Load(sv_dispatchthreadid.x, t7).a), elements.Load(sv_dispatchthreadid.x, t7).b, asint(elements.Load(sv_dispatchthreadid.x, t7).c.x), asint(elements.Load(sv_dispatchthreadid.x, t7).c.y));
	uint t8;
	float4 t1 = tex.Load(int3(sv_dispatchthreadid.xy, 0), int2(0, 0), t8);
	uint t9;
	float t2 = texels.Load(sv_dispatchthreadid.x, t9).x;
	uint t10;
	uint2 t3 = words.Load2(sv_dispatchthreadid.x * 8, t10);
	int t4 = CheckAccessFullyMapped(t7);
	int t5 = CheckAccessFullyMapped(t8);
	float4 t6 = (t5 ? t1 : 1) + (t4 ? float4(asfloat(t0.x), (float)t0.y, asfloat(t0.z), asfloat(t0.w)) : 0);
	output[sv_dispatchthreadid.x] = float4(t6.xy + (float2)t3, t6.z + (float)t10, t6.w) + (float)t9;
}
