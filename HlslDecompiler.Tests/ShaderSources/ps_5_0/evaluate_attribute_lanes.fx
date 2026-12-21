struct PS_IN
{
	float4 sv_position : SV_Position;
	noperspective float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = EvaluateAttributeSnapped(i.normal.xy, int2(3, -2));
	return float4(t0.y + 1, 2 * t0.x, 0, 1);
}
