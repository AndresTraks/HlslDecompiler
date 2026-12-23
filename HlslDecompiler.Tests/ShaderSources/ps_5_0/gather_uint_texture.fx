SamplerState s0;
Texture2D<uint> ids;
Texture2D<int2> offs;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	int3 t1 = ids.Gather(s0, sv_position.xy).xyw;
	return float4(asfloat(ids.Load(int3(t0, 0)).x), 0.5 * (float)(offs.Load(int3(t0, 0)).x), (float)(uint)(t1.x + t1.z), asfloat(t1.y ^ ids.Load(int3(t0, 0)).x));
}
