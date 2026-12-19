float x;

float4 main(float4 a : A) : SV_Target
{
	return float4(((float)(uint)(x + 3)).xx, a.x, (float)(uint)(x + 3));
}
