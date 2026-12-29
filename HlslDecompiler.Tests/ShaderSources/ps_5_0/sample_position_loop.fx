cbuffer C : register(b0)
{
	int2 snap;
	uint count;
};

Texture2DMS<float4> ms;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float4 color : COLOR;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = 0;
	for (uint j = 0; j < count; j++) {
		t0 += EvaluateAttributeAtSample(i.color, j) * (ms.GetSamplePosition(j).x * ms.GetSamplePosition(j).y + 1);
	}
	return float4(EvaluateAttributeCentroid(i.texcoord), EvaluateAttributeSnapped(i.texcoord, snap)) + t0 / (float)count;
}
