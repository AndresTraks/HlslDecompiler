min16float l : register(c0);
uint k : register(c1);

struct PS_IN
{
	min16float a : A;
	min16float2 b : B;
};

float4 main(PS_IN i) : SV_Target
{
	return float4((float)asint((float)i.a), asfloat((1056964608 & ~8388607) | (asint((float)l) & 8388607)), (float2)(asint((float2)i.b) ^ k));
}
