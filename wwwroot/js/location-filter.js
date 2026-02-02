$(document).ready(function () {
   
    $('#RegionSelect').change(function () {
      
        var regionId = $(this).val();

       
        var $districtSelect = $('#DistrictSelect');

       
        $districtSelect.empty().append('<option value="">-- Filtrer par District --</option>');

        
        if (regionId) {
           
            $.ajax({
                url: '/Location/GetDistrictsByRegion', 
                type: 'GET',
              
                data: { regionName: regionId }, // regionId contiendra ici le texte "SUD-COMOE"
, 
                success: function (data) {
                  
                    if (data && data.length > 0) {
                      
                        $districtSelect.prop('disabled', false);

                        
                        $.each(data, function (index, item) {
                            $districtSelect.append($('<option>', {
                                value: item.id,
                                text: item.name
                            }));
                        });
                    } else {
                        
                        $districtSelect.prop('disabled', true);
                    }
                },
                error: function () {
                    console.error('Erreur lors du chargement des districts.');
                    alert('Impossible de charger les districts. Vérifiez la connexion au serveur.');
                }
            });
        } else {
            $districtSelect.prop('disabled', true);
        }
    });
    // --- 2. GESTION DU BOUTON FILTRER ---
    $('#BtnFiltrer').click(function () {
        var regionId = $('#RegionSelect').val();
        var districtId = $('#DistrictSelect').val();

        // On recharge la page avec les paramètres de filtrage dans l'URL
        // Cela permet au contrôleur de recevoir les IDs et de filtrer la base de données
        var url = window.location.pathname + '?regionId=' + regionId + '&districtId=' + districtId;
        window.location.href = url;
    });
});
});
