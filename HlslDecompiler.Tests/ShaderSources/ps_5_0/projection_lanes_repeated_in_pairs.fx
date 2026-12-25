float2 viewport;

struct PS_IN
{
	float4 texcoord : TEXCOORD;
	float4 texcoord1 : TEXCOORD1;
	float4 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = i.texcoord.xy * viewport / i.texcoord.w;
	return float4((i.texcoord1.y - t0.y) * (i.texcoord2.x - t0.x) - (i.texcoord1.x - t0.x) * (i.texcoord2.y - t0.y), length(i.texcoord1.xy - t0), length(i.texcoord2.xy - t0), 1);
}
