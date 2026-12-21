Texture2D<int> ids;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float t0 = (float)firstbithigh(ids.Load(int3((int2)sv_position.xy, 0)).x);
	return float4(float2(0.03125, 3) * t0, 0, 1);
}
