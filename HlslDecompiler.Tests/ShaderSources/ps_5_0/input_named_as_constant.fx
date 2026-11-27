float4 tint;

float4 main(float4 tint_ : TINT) : SV_Target
{
	return tint_ * tint;
}
