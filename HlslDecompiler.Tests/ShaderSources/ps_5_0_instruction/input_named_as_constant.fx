float4 tint;

float4 main(float4 tint_ : TINT) : SV_Target
{
	float4 o;

	o = tint_ * tint;

	return o;
}
