float x;

float4 main(float4 a : A) : SV_Target
{
	return float4((float)(uint)(3 + x), (float)(uint)(3 + x), a.x, (float)(uint)(3 + x));
}
